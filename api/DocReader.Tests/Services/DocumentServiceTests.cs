using DocReader.Api.Ai;
using DocReader.Api.Categories;
using DocReader.Api.Checks;
using DocReader.Api.Data;
using DocReader.Api.Dtos;
using DocReader.Api.Extraction;
using DocReader.Api.Files;
using DocReader.Api.Models;
using DocReader.Api.Services;
using DocReader.Tests.Fakes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DocReader.Tests.Services;

// Uses a real SQLite database kept in memory, so the queries are tested for real.
public class DocumentServiceTests : IDisposable
{
    private const string Alice = "user-alice";
    private const string Bob = "user-bob";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _db;
    private readonly FakeAiClient _ai = new();
    private readonly AiBudget _budget = TestBudget.Create(maxPerHour: 100, demoPerHour: 2);
    private readonly DocumentService _service;

    public DocumentServiceTests()
    {
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();

        _service = new DocumentService(
            _db,
            new ExtractionService(_ai, NullLogger<ExtractionService>.Instance),
            new TransactionCategorizer(_ai, NullLogger<TransactionCategorizer>.Instance),
            new CheckRunner(),
            _budget,
            NullLogger<DocumentService>.Instance);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    // Each upload uses slightly different bytes, so saved results from one test step
    // do not answer the next one unless a test wants that.
    private int _uploadNumber;

    private Task<DocumentDetail> Upload(string user, string json, bool keepFile = false, bool isDemo = false)
    {
        _ai.QueueAnswer(json);
        byte[] pdf = TestPdfs.WithText($"Upload number {++_uploadNumber}, with enough text to count as a text PDF.");
        return _service.CreateAsync(user, isDemo, "doc.pdf", pdf, FileKind.Pdf, keepFile, default);
    }

    [Fact]
    public async Task Users_only_see_their_own_documents()
    {
        var aliceDoc = await Upload(Alice, SampleJson.Invoice);

        Assert.Empty(await _service.ListAsync(Bob, null, null, false, default));
        Assert.Null(await _service.GetAsync(Bob, aliceDoc.Id, default));
        Assert.False(await _service.DeleteAsync(Bob, aliceDoc.Id, default));
        Assert.Single(await _service.ListAsync(Alice, null, null, false, default));
    }

    [Fact]
    public async Task Same_invoice_uploaded_twice_is_flagged_the_second_time()
    {
        var first = await Upload(Alice, SampleJson.Invoice);
        var second = await Upload(Alice, SampleJson.Invoice);

        Assert.Empty(first.Flags);
        Assert.Contains(second.Flags, f => f.Check == "duplicate-invoice");
    }

    [Fact]
    public async Task Duplicates_are_not_matched_across_users()
    {
        await Upload(Alice, SampleJson.Invoice);
        var bobs = await Upload(Bob, SampleJson.Invoice);

        Assert.DoesNotContain(bobs.Flags, f => f.Check == "duplicate-invoice");
    }

    [Fact]
    public async Task Editing_a_field_runs_the_checks_again()
    {
        var doc = await Upload(Alice, SampleJson.Invoice);
        var edited = doc.Data with { Invoice = doc.Data.Invoice! with { Total = 150m } };

        var updated = await _service.UpdateDataAsync(Alice, doc.Id, edited, default);

        var flag = Assert.Single(updated!.Flags);
        Assert.Equal("total", flag.Check);
        Assert.Equal(1, (await _service.ListAsync(Alice, null, null, false, default))[0].FlagCount);
    }

    [Fact]
    public async Task File_is_only_kept_when_asked()
    {
        var dropped = await Upload(Alice, SampleJson.Invoice);
        var kept = await Upload(Alice, SampleJson.Statement, keepFile: true);

        Assert.False(dropped.HasFile);
        Assert.Null(await _service.GetFileAsync(Alice, dropped.Id, default));
        Assert.True(kept.HasFile);
        Assert.NotNull(await _service.GetFileAsync(Alice, kept.Id, default));
        Assert.Null(await _service.GetFileAsync(Bob, kept.Id, default));
    }

    [Fact]
    public async Task Search_and_filters_narrow_the_history()
    {
        await Upload(Alice, SampleJson.Invoice);
        await Upload(Alice, SampleJson.Statement);

        Assert.Single(await _service.ListAsync(Alice, "maplewood", null, false, default));
        Assert.Single(await _service.ListAsync(Alice, null, DocumentType.BankStatement, false, default));
        Assert.Empty(await _service.ListAsync(Alice, null, null, flaggedOnly: true, default));
    }

    [Fact]
    public async Task Spending_adds_up_money_out_by_category()
    {
        _ai.CategoryAnswer = """{ "categories": ["Entertainment"] }""";
        await Upload(Alice, SampleJson.Statement);

        var spending = await _service.GetSpendingAsync(Alice, null, default);

        Assert.Equal(
            [new SpendingItem("Entertainment", 200m), new SpendingItem("Groceries", 150m)],
            spending);
    }

    [Fact]
    public async Task Transaction_limit_setting_is_used_by_the_checks()
    {
        await _service.SetTransactionLimitAsync(Alice, 100m, default);

        var doc = await Upload(Alice, SampleJson.Statement);

        Assert.Equal(3, doc.Flags.Count(f => f.Check == "large-transaction"));
    }

    private Task<DocumentDetail> UploadBytes(byte[] pdf, bool isDemo)
    {
        _ai.QueueAnswer(SampleJson.Invoice);
        return _service.CreateAsync(Alice, isDemo, "doc.pdf", pdf, FileKind.Pdf, false, default);
    }

    [Fact]
    public async Task Demo_upload_of_the_same_file_twice_only_calls_the_model_once()
    {
        byte[] pdf = TestPdfs.WithText("A demo visitor uploads this exact file two times in a row.");

        await UploadBytes(pdf, isDemo: true);
        await UploadBytes(pdf, isDemo: true);

        Assert.Equal(1, _ai.ExtractCalls);
    }

    [Fact]
    public async Task Real_user_results_are_not_saved_for_reuse()
    {
        await Upload(Alice, SampleJson.Invoice);

        Assert.Empty(_db.SavedResults);
    }

    [Fact]
    public async Task Demo_limit_stops_new_files_but_saved_results_still_work()
    {
        byte[] first = TestPdfs.WithText("First demo file, long enough to be read as text by the reader.");
        await UploadBytes(first, isDemo: true);
        await Upload(Alice, SampleJson.Invoice, isDemo: true);

        // The demo pool in this test allows two reads an hour.
        await Assert.ThrowsAsync<AiLimitException>(() => Upload(Alice, SampleJson.Invoice, isDemo: true));
        var again = await UploadBytes(first, isDemo: true);

        Assert.Equal("Maplewood Paper Co.", again.Data.Invoice!.Vendor);
        Assert.Equal(2, _ai.ExtractCalls);
    }
}

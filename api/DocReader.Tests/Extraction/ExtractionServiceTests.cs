using DocReader.Api.Extraction;
using DocReader.Api.Files;
using DocReader.Api.Models;
using DocReader.Api.Services;
using DocReader.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace DocReader.Tests.Extraction;

public class ExtractionServiceTests
{
    private static readonly byte[] TextPdf = TestPdfs.WithText(
        "Maplewood Paper Co.", "Invoice MW-1042", "Printer paper 85.00", "Total 113.00");

    private static ExtractionService Create(FakeAiClient ai) =>
        new(ai, NullLogger<ExtractionService>.Instance);

    [Fact]
    public async Task Returns_the_parsed_invoice()
    {
        var ai = new FakeAiClient().QueueAnswer(SampleJson.Invoice);

        var data = await Create(ai).ExtractAsync(TextPdf, FileKind.Pdf, default);

        Assert.Equal(DocumentType.Invoice, data.Type);
        Assert.Equal("MW-1042", data.Invoice!.InvoiceNumber);
        Assert.Equal(2, data.Invoice.LineItems.Count);
        Assert.Equal(1, ai.ExtractCalls);
    }

    [Fact]
    public async Task Retries_once_when_the_answer_does_not_match()
    {
        var ai = new FakeAiClient().QueueAnswer(SampleJson.BadDate).QueueAnswer(SampleJson.Invoice);

        var data = await Create(ai).ExtractAsync(TextPdf, FileKind.Pdf, default);

        Assert.Equal("Maplewood Paper Co.", data.Invoice!.Vendor);
        Assert.Equal(2, ai.ExtractCalls);
    }

    [Fact]
    public async Task Gives_a_clear_error_after_two_bad_answers()
    {
        var ai = new FakeAiClient().QueueAnswer("not json").QueueAnswer(SampleJson.BadDate);

        var error = await Assert.ThrowsAsync<ExtractionException>(
            () => Create(ai).ExtractAsync(TextPdf, FileKind.Pdf, default));

        Assert.Contains("could not read", error.Message);
        Assert.Equal(2, ai.ExtractCalls);
    }

    [Fact]
    public async Task Sends_text_for_a_normal_pdf()
    {
        var ai = new FakeAiClient().QueueAnswer(SampleJson.Invoice);

        await Create(ai).ExtractAsync(TextPdf, FileKind.Pdf, default);

        Assert.Contains("MW-1042", ai.SentTexts[0]);
        Assert.Empty(ai.SentImages[0]);
    }

    [Fact]
    public async Task Sends_the_page_image_for_a_scanned_pdf()
    {
        var ai = new FakeAiClient().QueueAnswer(SampleJson.Invoice);

        await Create(ai).ExtractAsync(TestPdfs.ScannedPage(), FileKind.Pdf, default);

        Assert.Null(ai.SentTexts[0]);
        Assert.Single(ai.SentImages[0]);
    }

    [Fact]
    public async Task Sends_a_photo_as_an_image()
    {
        var ai = new FakeAiClient().QueueAnswer(SampleJson.Invoice);

        await Create(ai).ExtractAsync(TestPdfs.TinyPng, FileKind.Png, default);

        Assert.Equal("image/png", ai.SentImages[0][0].MediaType);
    }

    [Fact]
    public async Task Model_outage_becomes_a_friendly_error()
    {
        var ai = new FakeAiClient { FailNextCall = true };

        var error = await Assert.ThrowsAsync<ExtractionException>(
            () => Create(ai).ExtractAsync(TextPdf, FileKind.Pdf, default));

        Assert.Contains("try again", error.Message);
    }

    [Fact]
    public async Task Broken_pdf_gives_a_clear_error_without_calling_the_model()
    {
        var ai = new FakeAiClient();
        byte[] broken = "%PDF-1.7 this is not really a pdf"u8.ToArray();

        await Assert.ThrowsAsync<ExtractionException>(() => Create(ai).ExtractAsync(broken, FileKind.Pdf, default));

        Assert.Equal(0, ai.ExtractCalls);
    }
}

public class ExtractionParserTests
{
    [Fact]
    public void Rejects_an_invoice_without_a_vendor()
    {
        string json = """{ "type": "invoice", "invoice": { "vendor": "", "lineItems": [] }, "statement": null }""";

        Assert.False(ExtractionParser.Parse(json).IsValid);
    }

    [Fact]
    public void Rejects_a_statement_type_with_no_statement_fields()
    {
        string json = """{ "type": "bankStatement", "invoice": null, "statement": null }""";

        Assert.False(ExtractionParser.Parse(json).IsValid);
    }

    [Fact]
    public void Accepts_a_valid_statement()
    {
        var result = ExtractionParser.Parse(SampleJson.Statement);

        Assert.True(result.IsValid);
        Assert.Equal(3, result.Data!.Statement!.Transactions.Count);
    }
}

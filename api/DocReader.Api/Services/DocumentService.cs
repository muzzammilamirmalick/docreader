using System.Text.Json;
using DocReader.Api.Ai;
using DocReader.Api.Checks;
using DocReader.Api.Data;
using DocReader.Api.Demo;
using DocReader.Api.Dtos;
using DocReader.Api.Files;
using DocReader.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DocReader.Api.Services;

// All document logic lives here so the controller stays thin and the logic is easy to test.
// Every method takes the user id and filters on it, so one user can never reach another's data.
public class DocumentService(
    AppDbContext db,
    IDocumentExtractor extractor,
    ITransactionCategorizer categorizer,
    CheckRunner checkRunner,
    AiBudget budget,
    ILogger<DocumentService> logger)
{
    public async Task<DocumentDetail> CreateAsync(
        string userId, bool isDemo, string fileName, byte[] bytes, FileKind kind, bool keepFile,
        CancellationToken cancellationToken)
    {
        DocumentData data = await ReadDocumentAsync(bytes, kind, isDemo, cancellationToken);

        var record = new DocumentRecord
        {
            UserId = userId,
            FileName = Path.GetFileName(fileName),
            ContentType = FileTypeDetector.ContentTypeFor(kind),
            UploadedAt = DateTime.UtcNow
        };

        if (keepFile)
            record.File = new StoredFile { Bytes = bytes };

        await ApplyDataAsync(record, data, cancellationToken);
        db.Documents.Add(record);
        await db.SaveChangesAsync(cancellationToken);

        // Log that a file was processed, never what was in it.
        logger.LogInformation(
            "Processed document {DocumentId} of type {Type} ({Size} bytes, kept: {Kept})",
            record.Id, record.Type, bytes.Length, keepFile);

        return ToDetail(record, hasFile: keepFile);
    }

    // Saves a document whose fields are already known (used to fill demo accounts).
    public async Task AddPreparedAsync(
        string userId, string fileName, string contentType, DocumentData data, byte[] bytes,
        DateTime uploadedAt, CancellationToken cancellationToken)
    {
        var record = new DocumentRecord
        {
            UserId = userId,
            FileName = fileName,
            ContentType = contentType,
            UploadedAt = uploadedAt,
            File = new StoredFile { Bytes = bytes }
        };

        await ApplyDataAsync(record, data, cancellationToken);
        db.Documents.Add(record);
        await db.SaveChangesAsync(cancellationToken);
    }

    // Uses a saved result when we have one for these exact bytes, otherwise asks the model
    // if the hourly budget allows it.
    private async Task<DocumentData> ReadDocumentAsync(
        byte[] bytes, FileKind kind, bool isDemo, CancellationToken cancellationToken)
    {
        string hash = DemoSamples.Hash(bytes);
        var saved = await db.SavedResults.FirstOrDefaultAsync(r => r.FileHash == hash, cancellationToken);
        if (saved is not null)
        {
            logger.LogInformation("Used a saved result instead of calling the model");
            return JsonSerializer.Deserialize<DocumentData>(saved.DataJson, AppJson.Options)!;
        }

        switch (budget.TryUse(isDemo))
        {
            case BudgetResult.DemoLimitReached:
                throw new AiLimitException(
                    "The demo has used its AI reads for this hour. The sample files below still work, because their results are saved.");
            case BudgetResult.SiteLimitReached:
                throw new AiLimitException("DocReader has reached its AI limit for this hour. Please try again later.");
        }

        DocumentData data = await extractor.ExtractAsync(bytes, kind, cancellationToken);

        if (data.Statement is not null)
        {
            var categorized = await categorizer.CategorizeAsync(data.Statement.Transactions, cancellationToken);
            data = data with { Statement = data.Statement with { Transactions = categorized } };
        }

        // Demo uploads are saved so the same file is free next time. The nightly reset clears them.
        // Real users' results are not saved here, so nothing is kept after they delete a document.
        if (isDemo)
        {
            db.SavedResults.Add(new SavedResult
            {
                FileHash = hash,
                DataJson = JsonSerializer.Serialize(data, AppJson.Options),
                CreatedAt = DateTime.UtcNow
            });
        }

        return data;
    }

    public async Task<DocumentDetail?> GetAsync(string userId, int id, CancellationToken cancellationToken)
    {
        var record = await FindAsync(userId, id, cancellationToken);
        return record is null ? null : ToDetail(record, await HasFileAsync(id, cancellationToken));
    }

    public async Task<DocumentDetail?> UpdateDataAsync(
        string userId, int id, DocumentData data, CancellationToken cancellationToken)
    {
        var record = await FindAsync(userId, id, cancellationToken);
        if (record is null)
            return null;

        await ApplyDataAsync(record, data, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return ToDetail(record, await HasFileAsync(id, cancellationToken));
    }

    public async Task<bool> DeleteAsync(string userId, int id, CancellationToken cancellationToken)
    {
        var record = await FindAsync(userId, id, cancellationToken);
        if (record is null)
            return false;

        db.Documents.Remove(record);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<StoredFile?> GetFileAsync(string userId, int id, CancellationToken cancellationToken)
    {
        return await db.StoredFiles
            .Where(f => f.DocumentRecordId == id)
            .Where(f => db.Documents.Any(d => d.Id == id && d.UserId == userId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<DocumentSummary>> ListAsync(
        string userId, string? search, DocumentType? type, bool flaggedOnly,
        CancellationToken cancellationToken)
    {
        var query = db.Documents.Where(d => d.UserId == userId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string pattern = $"%{search.Trim()}%";
            query = query.Where(d =>
                EF.Functions.Like(d.FileName, pattern) ||
                EF.Functions.Like(d.Label, pattern) ||
                (d.InvoiceNumber != null && EF.Functions.Like(d.InvoiceNumber, pattern)));
        }

        if (type is not null)
            query = query.Where(d => d.Type == type);

        if (flaggedOnly)
            query = query.Where(d => d.FlagCount > 0);

        return await query
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new DocumentSummary(
                d.Id, d.FileName, d.Type, d.UploadedAt, d.Label,
                d.DocumentDate, d.Total, d.FlagCount, d.File != null))
            .ToListAsync(cancellationToken);
    }

    // Adds up money going out by category. Pass a document id for one statement, or null for all.
    public async Task<List<SpendingItem>> GetSpendingAsync(
        string userId, int? documentId, CancellationToken cancellationToken)
    {
        var records = await db.Documents
            .Where(d => d.UserId == userId && d.Type == DocumentType.BankStatement)
            .Where(d => documentId == null || d.Id == documentId)
            .ToListAsync(cancellationToken);

        return records
            .SelectMany(r => ReadData(r).Statement?.Transactions ?? [])
            .Where(t => t.Amount < 0)
            .GroupBy(t => string.IsNullOrWhiteSpace(t.Category) ? "Other" : t.Category)
            .Select(g => new SpendingItem(g.Key, -g.Sum(t => t.Amount)))
            .OrderByDescending(item => item.Total)
            .ToList();
    }

    public async Task<decimal> GetTransactionLimitAsync(string userId, CancellationToken cancellationToken)
    {
        var settings = await db.UserSettings.FindAsync([userId], cancellationToken);
        return settings?.TransactionLimit ?? UserSettings.DefaultTransactionLimit;
    }

    public async Task SetTransactionLimitAsync(string userId, decimal limit, CancellationToken cancellationToken)
    {
        var settings = await db.UserSettings.FindAsync([userId], cancellationToken);
        if (settings is null)
        {
            settings = new UserSettings { UserId = userId };
            db.UserSettings.Add(settings);
        }

        settings.TransactionLimit = limit;
        await db.SaveChangesAsync(cancellationToken);
    }

    public static DocumentData ReadData(DocumentRecord record) =>
        JsonSerializer.Deserialize<DocumentData>(record.DataJson, AppJson.Options) ?? new DocumentData();

    // Checked separately so we never load the file bytes just to show a page.
    private Task<bool> HasFileAsync(int id, CancellationToken cancellationToken) =>
        db.StoredFiles.AnyAsync(f => f.DocumentRecordId == id, cancellationToken);

    private Task<DocumentRecord?> FindAsync(string userId, int id, CancellationToken cancellationToken) =>
        db.Documents.FirstOrDefaultAsync(d => d.Id == id && d.UserId == userId, cancellationToken);

    // Saves new data on the record and runs the checks again.
    private async Task ApplyDataAsync(DocumentRecord record, DocumentData data, CancellationToken cancellationToken)
    {
        var context = await BuildCheckContextAsync(record, cancellationToken);
        var flags = checkRunner.Run(data, context);

        record.Type = data.Type;
        record.DataJson = JsonSerializer.Serialize(data, AppJson.Options);
        record.FlagsJson = JsonSerializer.Serialize(flags, AppJson.Options);
        record.FlagCount = flags.Count;

        if (data.Statement is not null)
        {
            record.Label = data.Statement.BankName;
            record.DocumentDate = data.Statement.PeriodEnd;
            record.Total = data.Statement.ClosingBalance;
            record.InvoiceNumber = null;
        }
        else if (data.Invoice is not null)
        {
            record.Label = data.Invoice.Vendor;
            record.DocumentDate = data.Invoice.Date;
            record.Total = data.Invoice.Total;
            record.InvoiceNumber = string.IsNullOrWhiteSpace(data.Invoice.InvoiceNumber)
                ? null
                : Money.NormalizeInvoiceNumber(data.Invoice.InvoiceNumber);
        }
    }

    private async Task<CheckContext> BuildCheckContextAsync(DocumentRecord record, CancellationToken cancellationToken)
    {
        var others = await db.Documents
            .Where(d => d.UserId == record.UserId && d.Id != record.Id && d.InvoiceNumber != null)
            .Select(d => new { d.InvoiceNumber, d.FileName })
            .ToListAsync(cancellationToken);

        var otherNumbers = new Dictionary<string, string>();
        foreach (var other in others)
            otherNumbers.TryAdd(other.InvoiceNumber!, other.FileName);

        return new CheckContext
        {
            TransactionLimit = await GetTransactionLimitAsync(record.UserId, cancellationToken),
            OtherInvoiceNumbers = otherNumbers
        };
    }

    private static DocumentDetail ToDetail(DocumentRecord record, bool hasFile) =>
        new(
            record.Id,
            record.FileName,
            record.ContentType,
            record.UploadedAt,
            hasFile,
            ReadData(record),
            JsonSerializer.Deserialize<List<Flag>>(record.FlagsJson, AppJson.Options) ?? []);
}

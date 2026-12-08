using DocReader.Api.Models;

namespace DocReader.Api.Data;

// One uploaded document. The extracted fields and flags are stored as JSON
// because their shape depends on the document type.
public class DocumentRecord
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public DocumentType Type { get; set; }
    public DateTime UploadedAt { get; set; }

    // Copied out of the JSON so the history table can search and sort without parsing it.
    public string Label { get; set; } = "";
    public DateOnly? DocumentDate { get; set; }
    public decimal? Total { get; set; }
    public string? InvoiceNumber { get; set; }
    public int FlagCount { get; set; }

    public string DataJson { get; set; } = "{}";
    public string FlagsJson { get; set; } = "[]";

    // Only set when the user ticked "keep file".
    public StoredFile? File { get; set; }
}

public class StoredFile
{
    public int Id { get; set; }
    public int DocumentRecordId { get; set; }
    public byte[] Bytes { get; set; } = [];
}

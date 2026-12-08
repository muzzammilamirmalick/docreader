using DocReader.Api.Models;

namespace DocReader.Api.Dtos;

// One row in the history table.
public record DocumentSummary(
    int Id,
    string FileName,
    DocumentType Type,
    DateTime UploadedAt,
    string Label,
    DateOnly? DocumentDate,
    decimal? Total,
    int FlagCount,
    bool HasFile);

// Everything the review screen needs.
public record DocumentDetail(
    int Id,
    string FileName,
    string ContentType,
    DateTime UploadedAt,
    bool HasFile,
    DocumentData Data,
    List<Flag> Flags);

public record SettingsDto(decimal TransactionLimit);

public record SpendingItem(string Category, decimal Total);

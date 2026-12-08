using DocReader.Api.Files;
using DocReader.Api.Models;

namespace DocReader.Api.Services;

// Turns raw file bytes into structured data. The real version calls the model,
// tests use a fake so they never hit the network.
public interface IDocumentExtractor
{
    Task<DocumentData> ExtractAsync(byte[] bytes, FileKind kind, CancellationToken cancellationToken);
}

// Thrown when a document cannot be read. The message is safe to show to the user.
public class ExtractionException(string message) : Exception(message);

// Thrown when the hourly AI budget is used up. The message is safe to show to the user.
public class AiLimitException(string message) : ExtractionException(message);

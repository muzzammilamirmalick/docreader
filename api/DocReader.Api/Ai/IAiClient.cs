namespace DocReader.Api.Ai;

public record AiImage(byte[] Bytes, string MediaType);

// The only place the app talks to the model. Both methods return the raw JSON text
// so the caller can validate it, and tests can hand back broken JSON on purpose.
public interface IAiClient
{
    Task<string> ExtractAsync(string? text, IReadOnlyList<AiImage> images, CancellationToken cancellationToken);

    Task<string> CategorizeAsync(
        IReadOnlyList<string> descriptions, IReadOnlyList<string> categories, CancellationToken cancellationToken);
}

// Thrown when the model could not be reached or refused. The message is safe to log.
public class AiException(string message, Exception? inner = null) : Exception(message, inner);

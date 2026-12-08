using DocReader.Api.Ai;
using DocReader.Api.Files;
using DocReader.Api.Models;
using DocReader.Api.Services;

namespace DocReader.Api.Extraction;

public class ExtractionService(IAiClient ai, ILogger<ExtractionService> logger) : IDocumentExtractor
{
    // The model API accepts images up to 5 MB each.
    public const int MaxImageBytes = 5 * 1024 * 1024;

    private const int MaxAttempts = 2;

    public async Task<DocumentData> ExtractAsync(byte[] bytes, FileKind kind, CancellationToken cancellationToken)
    {
        var (text, images) = PrepareInput(bytes, kind);

        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            string json;
            try
            {
                json = await ai.ExtractAsync(text, images, cancellationToken);
            }
            catch (AiException ex)
            {
                logger.LogWarning("Extraction call failed: {Reason}", ex.Message);
                throw new ExtractionException("The reading service is not available right now. Please try again in a minute.");
            }

            var result = ExtractionParser.Parse(json);
            if (result.IsValid)
                return result.Data!;

            logger.LogWarning("Extraction attempt {Attempt} was rejected: {Problem}", attempt, result.Problem);
        }

        throw new ExtractionException(
            "We could not read this document reliably. Make sure it is an invoice, receipt or bank statement and try again.");
    }

    // Decides what to send: cleaned text when the PDF has it, page images when it is a scan or a photo.
    private static (string? Text, List<AiImage> Images) PrepareInput(byte[] bytes, FileKind kind)
    {
        if (kind == FileKind.Png || kind == FileKind.Jpeg)
        {
            var image = new AiImage(bytes, FileTypeDetector.ContentTypeFor(kind));
            return (null, [CheckImageSize(image)]);
        }

        PdfContent pdf;
        try
        {
            pdf = PdfReader.Read(bytes);
        }
        catch (Exception)
        {
            throw new ExtractionException("This PDF could not be opened. It may be damaged or password protected.");
        }

        if (pdf.HasText)
            return (TextCleaner.Clean(pdf.Text), []);

        if (pdf.PageImages.Count == 0)
            throw new ExtractionException("This PDF has no text or page images we can read.");

        return (null, pdf.PageImages.Select(CheckImageSize).ToList());
    }

    private static AiImage CheckImageSize(AiImage image)
    {
        if (image.Bytes.Length > MaxImageBytes)
            throw new ExtractionException("This image is larger than 5 MB. Please upload a smaller copy.");
        return image;
    }
}

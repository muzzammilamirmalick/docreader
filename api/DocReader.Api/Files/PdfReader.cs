using System.Text;
using DocReader.Api.Ai;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace DocReader.Api.Files;

public record PdfContent(string Text, List<AiImage> PageImages)
{
    // A scanned PDF has pictures of pages but little or no real text.
    public bool HasText => Text.Count(char.IsLetterOrDigit) >= 30;
}

public static class PdfReader
{
    // Enough for a long statement while keeping a single request a sensible size.
    public const int MaxPages = 10;

    public static PdfContent Read(byte[] bytes)
    {
        using var document = PdfDocument.Open(bytes);

        var text = new StringBuilder();
        var images = new List<AiImage>();

        foreach (var page in document.GetPages().Take(MaxPages))
        {
            text.AppendLine(ContentOrderTextExtractor.GetText(page));

            // A scanned page is usually one big picture, so keep the largest image on each page.
            var largest = page.GetImages()
                .Select(ToAiImage)
                .Where(image => image is not null)
                .OrderByDescending(image => image!.Bytes.Length)
                .FirstOrDefault();

            if (largest is not null)
                images.Add(largest);
        }

        return new PdfContent(text.ToString(), images);
    }

    private static AiImage? ToAiImage(UglyToad.PdfPig.Content.IPdfImage image)
    {
        if (image.TryGetPng(out byte[]? png) && png is not null)
            return new AiImage(png, "image/png");

        // Scans are often stored as JPEG, which the model can read as is.
        byte[] raw = image.RawBytes.ToArray();
        if (FileTypeDetector.Detect(raw) == FileKind.Jpeg)
            return new AiImage(raw, "image/jpeg");

        return null;
    }
}

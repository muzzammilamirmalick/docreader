namespace DocReader.Api.Files;

// Looks at the first bytes of the file (the "magic number") instead of trusting
// the file name, so a renamed .exe cannot pass as a .pdf.
public static class FileTypeDetector
{
    public const long MaxFileSize = 10 * 1024 * 1024;

    private static readonly byte[] PdfStart = "%PDF-"u8.ToArray();
    private static readonly byte[] PngStart = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegStart = [0xFF, 0xD8, 0xFF];

    public static FileKind Detect(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith(PdfStart)) return FileKind.Pdf;
        if (bytes.StartsWith(PngStart)) return FileKind.Png;
        if (bytes.StartsWith(JpegStart)) return FileKind.Jpeg;
        return FileKind.Unknown;
    }

    public static string ContentTypeFor(FileKind kind) => kind switch
    {
        FileKind.Pdf => "application/pdf",
        FileKind.Png => "image/png",
        FileKind.Jpeg => "image/jpeg",
        _ => "application/octet-stream"
    };
}

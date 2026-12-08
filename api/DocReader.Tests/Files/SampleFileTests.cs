using DocReader.Api.Extraction;
using DocReader.Api.Files;

namespace DocReader.Tests.Files;

// Makes sure the demo files in samples/ go down the path we expect.
public class SampleFileTests
{
    private static byte[] Sample(string name)
    {
        // Walk up from the test output folder to the repo root.
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !Directory.Exists(Path.Combine(folder.FullName, "samples")))
            folder = folder.Parent;

        return File.ReadAllBytes(Path.Combine(folder!.FullName, "samples", name));
    }

    [Theory]
    [InlineData("maplewood-invoice.pdf", "MW-1042")]
    [InlineData("harbourline-invoice.pdf", "HWS-2207")]
    [InlineData("pinecrest-statement-april.pdf", "Riverbend Auto")]
    public void Text_pdfs_are_read_as_text(string file, string expectedText)
    {
        var pdf = PdfReader.Read(Sample(file));

        Assert.True(pdf.HasText);
        Assert.Contains(expectedText, pdf.Text);
    }

    [Fact]
    public void Account_number_on_the_statement_is_masked_before_sending()
    {
        string text = TextCleaner.Clean(PdfReader.Read(Sample("pinecrest-statement-april.pdf")).Text);

        Assert.DoesNotContain("7654321", text);
        Assert.Contains("****4321", text);
    }

    [Fact]
    public void Scanned_pdf_falls_back_to_the_page_image()
    {
        var pdf = PdfReader.Read(Sample("cedar-hardware-receipt-scan.pdf"));

        Assert.False(pdf.HasText);
        Assert.Equal("image/jpeg", Assert.Single(pdf.PageImages).MediaType);
    }

    [Fact]
    public void Png_receipt_is_detected_by_content()
    {
        Assert.Equal(FileKind.Png, FileTypeDetector.Detect(Sample("bluefin-cafe-receipt.png")));
    }
}

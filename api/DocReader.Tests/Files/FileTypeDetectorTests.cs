using System.Text;
using DocReader.Api.Files;
using DocReader.Tests.Fakes;

namespace DocReader.Tests.Files;

public class FileTypeDetectorTests
{
    [Fact]
    public void Detects_pdf() =>
        Assert.Equal(FileKind.Pdf, FileTypeDetector.Detect(TestPdfs.WithText("hello")));

    [Fact]
    public void Detects_png() =>
        Assert.Equal(FileKind.Png, FileTypeDetector.Detect(TestPdfs.TinyPng));

    [Fact]
    public void Detects_jpeg() =>
        Assert.Equal(FileKind.Jpeg, FileTypeDetector.Detect([0xFF, 0xD8, 0xFF, 0xE0, 0x00]));

    [Theory]
    [InlineData("MZ this is a windows program")]
    [InlineData("<html>renamed to invoice.pdf</html>")]
    [InlineData("")]
    public void Rejects_anything_else(string content) =>
        Assert.Equal(FileKind.Unknown, FileTypeDetector.Detect(Encoding.ASCII.GetBytes(content)));
}

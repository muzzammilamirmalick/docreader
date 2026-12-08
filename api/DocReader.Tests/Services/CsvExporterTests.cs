using DocReader.Api.Services;
using DocReader.Tests.Checks;

namespace DocReader.Tests.Services;

public class CsvExporterTests
{
    [Fact]
    public void Text_with_commas_and_quotes_is_escaped()
    {
        Assert.Equal("\"Paper, \"\"A4\"\"\"", CsvExporter.Text("Paper, \"A4\""));
    }

    [Fact]
    public void Text_that_looks_like_a_formula_is_made_safe()
    {
        Assert.Equal("\"'=HYPERLINK(1)\"", CsvExporter.Text("=HYPERLINK(1)"));
    }

    [Fact]
    public void Statement_export_has_one_row_per_transaction()
    {
        string csv = CsvExporter.Document(TestDocuments.Statement(0m, 30m, 10m, 20m));

        string[] lines = csv.Trim().Split('\n');
        Assert.Equal(3, lines.Length);
        Assert.StartsWith("Date,Description,Category,Amount", lines[0]);
    }
}

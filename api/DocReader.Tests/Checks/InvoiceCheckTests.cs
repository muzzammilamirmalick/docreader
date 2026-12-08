using DocReader.Api.Checks;
using DocReader.Api.Models;
using static DocReader.Tests.Checks.TestDocuments;

namespace DocReader.Tests.Checks;

public class LineItemsCheckTests
{
    private readonly LineItemsCheck _check = new();
    private readonly CheckContext _context = new();

    [Fact]
    public void No_flag_when_line_items_add_up()
    {
        var doc = Invoice(subtotal: 100m, lineAmounts: [60m, 40m]);

        Assert.Empty(_check.Run(doc, _context));
    }

    [Fact]
    public void Flags_when_line_items_do_not_add_up()
    {
        var doc = Invoice(subtotal: 100m, lineAmounts: [60m, 30m]);

        var flag = Assert.Single(_check.Run(doc, _context));

        Assert.Equal(Severity.Error, flag.Severity);
        Assert.Equal(90m, flag.Expected);
        Assert.Equal(100m, flag.Found);
        Assert.Equal(10m, flag.Difference);
    }

    [Fact]
    public void Allows_one_cent_of_rounding()
    {
        var doc = Invoice(subtotal: 100.01m, lineAmounts: [33.33m, 33.33m, 33.34m]);

        Assert.Empty(_check.Run(doc, _context));
    }

    [Fact]
    public void Skips_when_there_are_no_line_items()
    {
        var doc = Invoice(subtotal: 100m);

        Assert.Empty(_check.Run(doc, _context));
    }

    [Fact]
    public void Skips_when_subtotal_is_missing()
    {
        var doc = Invoice(subtotal: null, lineAmounts: [5m]);

        Assert.Empty(_check.Run(doc, _context));
    }
}

public class HstCheckTests
{
    private readonly HstCheck _check = new();
    private readonly CheckContext _context = new();

    [Fact]
    public void No_flag_when_tax_is_13_percent()
    {
        var doc = Invoice(subtotal: 200m, tax: 26m, total: 226m);

        Assert.Empty(_check.Run(doc, _context));
    }

    [Fact]
    public void Warns_when_tax_is_not_13_percent()
    {
        // 5% GST instead of 13% HST
        var doc = Invoice(subtotal: 200m, tax: 10m, total: 210m);

        var flag = Assert.Single(_check.Run(doc, _context));

        Assert.Equal(Severity.Warning, flag.Severity);
        Assert.Equal(26m, flag.Expected);
        Assert.Equal(10m, flag.Found);
        Assert.Equal(-16m, flag.Difference);
    }

    [Fact]
    public void Rounds_expected_tax_to_the_cent()
    {
        // 10.05 * 0.13 = 1.3065, which rounds to 1.31
        var doc = Invoice(subtotal: 10.05m, tax: 1.31m, total: 11.36m);

        Assert.Empty(_check.Run(doc, _context));
    }

    [Fact]
    public void Skips_when_there_is_no_tax_line()
    {
        var doc = Invoice(subtotal: 50m, tax: null, total: 50m);

        Assert.Empty(_check.Run(doc, _context));
    }
}

public class TotalCheckTests
{
    private readonly TotalCheck _check = new();
    private readonly CheckContext _context = new();

    [Fact]
    public void No_flag_when_subtotal_plus_tax_equals_total()
    {
        Assert.Empty(_check.Run(Invoice(subtotal: 100m, tax: 13m, total: 113m), _context));
    }

    [Fact]
    public void Flags_when_total_is_wrong()
    {
        var flag = Assert.Single(_check.Run(Invoice(subtotal: 100m, tax: 13m, total: 131m), _context));

        Assert.Equal(113m, flag.Expected);
        Assert.Equal(131m, flag.Found);
        Assert.Equal(18m, flag.Difference);
    }

    [Fact]
    public void Treats_missing_tax_as_zero()
    {
        Assert.Empty(_check.Run(Invoice(subtotal: 40m, tax: null, total: 40m), _context));
    }
}

public class DuplicateInvoiceCheckTests
{
    private readonly DuplicateInvoiceCheck _check = new();

    [Fact]
    public void Flags_an_invoice_number_seen_before()
    {
        var context = new CheckContext
        {
            OtherInvoiceNumbers = new Dictionary<string, string> { ["INV-001"] = "march.pdf" }
        };

        var flag = Assert.Single(_check.Run(Invoice(invoiceNumber: "INV-001"), context));

        Assert.Equal(Severity.Error, flag.Severity);
        Assert.Contains("march.pdf", flag.Message);
        Assert.Null(flag.Difference);
    }

    [Fact]
    public void Ignores_case_and_spaces_when_matching()
    {
        var context = new CheckContext
        {
            OtherInvoiceNumbers = new Dictionary<string, string> { ["INV-001"] = "march.pdf" }
        };

        Assert.Single(_check.Run(Invoice(invoiceNumber: " inv-001 "), context));
    }

    [Fact]
    public void No_flag_for_a_new_invoice_number()
    {
        var context = new CheckContext
        {
            OtherInvoiceNumbers = new Dictionary<string, string> { ["INV-001"] = "march.pdf" }
        };

        Assert.Empty(_check.Run(Invoice(invoiceNumber: "INV-002"), context));
    }

    [Fact]
    public void Skips_documents_without_an_invoice_number()
    {
        Assert.Empty(_check.Run(Invoice(invoiceNumber: null), new CheckContext()));
    }
}

namespace DocReader.Api.Checks;

public static class Money
{
    // Allow one cent of rounding so we do not flag documents that round each line.
    public const decimal Tolerance = 0.01m;

    public static bool AreEqual(decimal a, decimal b) => Math.Abs(a - b) <= Tolerance;

    public static decimal Round(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    // "inv-001 " and "INV-001" should count as the same invoice.
    public static string NormalizeInvoiceNumber(string number) =>
        number.Trim().ToUpperInvariant();
}

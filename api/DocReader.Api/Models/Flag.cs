namespace DocReader.Api.Models;

public enum Severity
{
    Error,
    Warning
}

// One problem found by a check. Expected, Found and Difference are left empty
// when the problem is not about an amount (for example a duplicate invoice number).
public record Flag(
    string Check,
    Severity Severity,
    string Message,
    decimal? Expected = null,
    decimal? Found = null,
    decimal? Difference = null);

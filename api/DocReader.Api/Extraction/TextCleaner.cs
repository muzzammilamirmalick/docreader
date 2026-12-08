using System.Text.RegularExpressions;

namespace DocReader.Api.Extraction;

// Trims the PDF text down to what the model needs before it leaves the server.
public static partial class TextCleaner
{
    public const int MaxLength = 30_000;

    public static string Clean(string text)
    {
        string masked = MaskAccountNumbers(text);

        var lines = masked
            .Split('\n')
            .Select(line => ExtraSpaces().Replace(line, " ").Trim())
            .Where(line => line.Length > 0);

        string cleaned = string.Join('\n', lines);
        return cleaned.Length <= MaxLength ? cleaned : cleaned[..MaxLength];
    }

    // The model does not need full card or account numbers to read a document,
    // so only the last four digits are sent.
    public static string MaskAccountNumbers(string text)
    {
        text = CardNumber().Replace(text, m => Mask(m.Value));
        text = BankAccount().Replace(text, m => Mask(m.Value));
        text = LongDigitRun().Replace(text, m => Mask(m.Value));
        return text;
    }

    private static string Mask(string value)
    {
        string digits = new(value.Where(char.IsDigit).ToArray());
        return "****" + digits[^4..];
    }

    // 4111 1111 1111 1111 or 4111-1111-1111-1111
    [GeneratedRegex(@"\b\d{4}([ -]?)\d{4}\1\d{4}\1\d{4}\b")]
    private static partial Regex CardNumber();

    // Canadian transit-institution-account, for example 12345-003-1234567
    [GeneratedRegex(@"\b\d{3,5}-\d{3}-\d{5,12}\b")]
    private static partial Regex BankAccount();

    // Any plain run of 9 or more digits
    [GeneratedRegex(@"\b\d{9,}\b")]
    private static partial Regex LongDigitRun();

    [GeneratedRegex(@"[ \t\r]+")]
    private static partial Regex ExtraSpaces();
}

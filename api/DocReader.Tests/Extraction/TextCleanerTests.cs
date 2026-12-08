using DocReader.Api.Extraction;

namespace DocReader.Tests.Extraction;

public class TextCleanerTests
{
    [Theory]
    [InlineData("Card 4111 1111 1111 1234", "Card ****1234")]
    [InlineData("Card 4111-1111-1111-1234", "Card ****1234")]
    [InlineData("Account 12345-003-7654321", "Account ****4321")]
    [InlineData("Account 000123456789", "Account ****6789")]
    public void Masks_card_and_account_numbers(string input, string expected)
    {
        Assert.Equal(expected, TextCleaner.MaskAccountNumbers(input));
    }

    [Theory]
    [InlineData("2026-04-01 Coffee 4.50")]
    [InlineData("Invoice INV-10442")]
    [InlineData("Total 1,234,567.89")]
    public void Leaves_dates_amounts_and_invoice_numbers_alone(string input)
    {
        Assert.Equal(input, TextCleaner.MaskAccountNumbers(input));
    }

    [Fact]
    public void Removes_extra_spaces_and_blank_lines()
    {
        string cleaned = TextCleaner.Clean("Total     113.00 \n\n\n  Thank you  ");

        Assert.Equal("Total 113.00\nThank you", cleaned);
    }
}

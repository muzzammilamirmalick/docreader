namespace DocReader.Api.Ai;

public static class Prompts
{
    public const string Extraction = """
        You read financial documents and return their fields as JSON.

        First decide the type:
        - "invoice": a bill asking for payment, usually with an invoice number.
        - "receipt": proof of a purchase that was already paid.
        - "bankStatement": a list of account transactions with opening and closing balances.

        Rules:
        - Fill in "invoice" for invoices and receipts, and set "statement" to null.
        - Fill in "statement" for bank statements, and set "invoice" to null.
        - Copy numbers exactly as printed. Do not fix math errors, they are checked later.
        - Dates use the format YYYY-MM-DD. Use null when a value is not on the document.
        - On statements, money going out is negative and money coming in is positive.
        - Some account or card numbers are masked with asterisks. Leave them as they are.
        """;

    public const string Categorize = """
        You sort bank transactions into spending categories.
        Return one category for each description, in the same order.
        Only use categories from the list you are given. Use "Other" when unsure.
        """;
}

namespace DocReader.Tests.Fakes;

// Answers shaped like the real model output.
public static class SampleJson
{
    public const string Invoice = """
        {
          "type": "invoice",
          "invoice": {
            "vendor": "Maplewood Paper Co.",
            "date": "2026-03-14",
            "invoiceNumber": "MW-1042",
            "lineItems": [
              { "description": "Printer paper", "quantity": 10, "unitPrice": 8.5, "amount": 85.00 },
              { "description": "Toner", "quantity": 1, "unitPrice": 15, "amount": 15.00 }
            ],
            "subtotal": 100.00,
            "tax": 13.00,
            "total": 113.00
          },
          "statement": null
        }
        """;

    public const string Statement = """
        {
          "type": "bankStatement",
          "invoice": null,
          "statement": {
            "bankName": "Northern Lakes Credit Union",
            "periodStart": "2026-04-01",
            "periodEnd": "2026-04-30",
            "openingBalance": 1000.00,
            "closingBalance": 850.00,
            "transactions": [
              { "date": "2026-04-02", "description": "Payroll Deposit", "amount": 200.00 },
              { "date": "2026-04-05", "description": "Corner Grocery", "amount": -150.00 },
              { "date": "2026-04-09", "description": "Lakeside Bowling", "amount": -200.00 }
            ]
          }
        }
        """;

    // Valid JSON, but the date is not a date, so it does not fit our C# record.
    public const string BadDate = """
        { "type": "invoice", "invoice": { "vendor": "X", "date": "March 14th", "lineItems": [] }, "statement": null }
        """;
}

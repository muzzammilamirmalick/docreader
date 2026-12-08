using System.Text.Json;

namespace DocReader.Api.Ai;

// JSON schemas sent with each request so the model answers in the shape we expect.
// We still validate the answer in C# afterwards (see ExtractionParser).
public static class Schemas
{
    public static readonly Dictionary<string, JsonElement> Extraction = Parse("""
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["type", "invoice", "statement"],
          "properties": {
            "type": { "type": "string", "enum": ["invoice", "receipt", "bankStatement"] },
            "invoice": {
              "anyOf": [
                { "type": "null" },
                {
                  "type": "object",
                  "additionalProperties": false,
                  "required": ["vendor", "date", "invoiceNumber", "lineItems", "subtotal", "tax", "total"],
                  "properties": {
                    "vendor": { "type": "string" },
                    "date": { "anyOf": [{ "type": "string", "description": "YYYY-MM-DD" }, { "type": "null" }] },
                    "invoiceNumber": { "anyOf": [{ "type": "string" }, { "type": "null" }] },
                    "lineItems": {
                      "type": "array",
                      "items": {
                        "type": "object",
                        "additionalProperties": false,
                        "required": ["description", "quantity", "unitPrice", "amount"],
                        "properties": {
                          "description": { "type": "string" },
                          "quantity": { "anyOf": [{ "type": "number" }, { "type": "null" }] },
                          "unitPrice": { "anyOf": [{ "type": "number" }, { "type": "null" }] },
                          "amount": { "type": "number" }
                        }
                      }
                    },
                    "subtotal": { "anyOf": [{ "type": "number" }, { "type": "null" }] },
                    "tax": { "anyOf": [{ "type": "number" }, { "type": "null" }] },
                    "total": { "anyOf": [{ "type": "number" }, { "type": "null" }] }
                  }
                }
              ]
            },
            "statement": {
              "anyOf": [
                { "type": "null" },
                {
                  "type": "object",
                  "additionalProperties": false,
                  "required": ["bankName", "periodStart", "periodEnd", "openingBalance", "closingBalance", "transactions"],
                  "properties": {
                    "bankName": { "type": "string" },
                    "periodStart": { "anyOf": [{ "type": "string", "description": "YYYY-MM-DD" }, { "type": "null" }] },
                    "periodEnd": { "anyOf": [{ "type": "string", "description": "YYYY-MM-DD" }, { "type": "null" }] },
                    "openingBalance": { "type": "number" },
                    "closingBalance": { "type": "number" },
                    "transactions": {
                      "type": "array",
                      "items": {
                        "type": "object",
                        "additionalProperties": false,
                        "required": ["date", "description", "amount"],
                        "properties": {
                          "date": { "type": "string", "description": "YYYY-MM-DD" },
                          "description": { "type": "string" },
                          "amount": { "type": "number" }
                        }
                      }
                    }
                  }
                }
              ]
            }
          }
        }
        """);

    public static readonly Dictionary<string, JsonElement> Categories = Parse("""
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["categories"],
          "properties": {
            "categories": { "type": "array", "items": { "type": "string" } }
          }
        }
        """);

    private static Dictionary<string, JsonElement> Parse(string json) =>
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;
}

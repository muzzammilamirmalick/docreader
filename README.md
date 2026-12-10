# DocReader

DocReader reads invoices, receipts and bank statements, turns them into clean structured data, and flags any numbers that do not add up.

![DocReader in 20 seconds: try the demo, upload a sample, edit a field, see spending](docs/demo.gif)

**Try it:** open [docreader-muzz.azurewebsites.net](https://docreader-muzz.azurewebsites.net) and click **Try the demo**. No sign up, and the sample data is already loaded.

| Review | History | Spending |
| --- | --- | --- |
| ![Review](web/public/screenshots/review.png) | ![History](web/public/screenshots/history.png) | ![Spending](web/public/screenshots/spending.png) |

## What it does

- **Upload** a PDF, PNG or JPG (up to 10 MB) by drag and drop. The file type is checked by its content, not its name.
- **Extract** the fields: vendor, date, invoice number, line items, subtotal, tax and total for invoices and receipts; bank, period, balances and transactions for statements.
- **Check** the numbers with plain C# rules (no AI), so every flag can be explained.
- **Review** the original next to the extracted fields. Edit any field and the checks run again.
- **History** of every document with search, filters and flag counts.
- **Spending** by category for bank statements.
- **Export** history or a single document to CSV.

## The demo

- **One click, no sign up.** "Try the demo" creates a throwaway account for that visitor, already filled with the seven sample documents, and signs them in. Visitors never see each other's uploads.
- **Samples upload instantly.** Each sample's result is saved under the file's SHA-256 hash, so uploading a sample never calls the model. This is also the fallback when the AI limit is reached.
- **Costs are capped.** Demo visitors share a small pool of AI reads per hour (`AiBudget:DemoReadsPerHour`, default 10), and the whole site has an hourly cap (`AiBudget:MaxReadsPerHour`, default 40). A demo visitor's upload is saved too, so the same file never costs twice.
- **The key stays on the server.** The browser only talks to this API. The Anthropic key lives in server settings, and visitors never need one.
- **Reset every night.** A background job deletes all demo accounts and their data at `Demo:ResetHourUtc` (default 08:00 UTC, early morning in Toronto). Real accounts are not touched.
- Starting a demo is rate limited per IP address (`RateLimits:DemoStartsPerHour`, default 10), and the demo can be turned off with `Demo:Enabled`.

## How it works

```mermaid
flowchart LR
    A[Upload] --> B{File type<br/>by content}
    B -->|PDF with text| C[PdfPig reads text]
    B -->|Scanned PDF| D[Page image]
    B -->|PNG / JPG| D
    C --> E[Mask account numbers<br/>trim text]
    E --> F[Claude model<br/>JSON schema]
    D --> F
    F --> G{Matches C# record?}
    G -->|No| F2[Retry once] --> G
    G -->|Yes| H[Keyword categories<br/>model only for leftovers]
    H --> I[C# checks]
    I --> J[(SQLite / Azure SQL)]
```

1. The API checks the file's first bytes to confirm it is really a PDF, PNG or JPG.
2. For a PDF, PdfPig pulls out the text. If there is almost no text (a scan), the page image is sent instead.
3. Before text leaves the server, card and account numbers are masked down to their last four digits and extra whitespace is removed.
4. The model returns JSON in a fixed schema. The API parses it into C# records and validates it. If it does not fit, it asks once more, then shows a clear error.
5. Statement transactions are categorized with keyword rules first. Only descriptions that no rule matches are sent to the model, and only the descriptions (no amounts or dates).
6. The checks run, and the result is saved. The original file is thrown away unless the user ticked "keep file".

## Checks

All checks are plain C# in [`api/DocReader.Api/Checks`](api/DocReader.Api/Checks). Each flag shows what was expected, what was found and the difference. Amounts within one cent are treated as equal so rounding does not cause false alarms.

| Check | Applies to | Level | Rule |
| --- | --- | --- | --- |
| Line items | Invoices, receipts | Error | Line item amounts must add up to the subtotal. |
| HST | Invoices, receipts | Warning | Tax should be 13% of the subtotal (Ontario HST). A warning because some items are exempt or taxed differently. |
| Total | Invoices, receipts | Error | Subtotal plus tax must equal the total. |
| Balance | Bank statements | Error | Opening balance plus all transactions must equal the closing balance. |
| Duplicate invoice | Invoices, receipts | Error | The same invoice number (ignoring case and spaces) was already uploaded by this user. |
| Large transaction | All | Warning | Any single transaction, or an invoice total, over the limit set on the Settings page (default $5,000). |

## Run it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Node.js 22 or newer](https://nodejs.org/).

**1. Add your Anthropic API key** (stored outside the repo with user-secrets):

```bash
cd api/DocReader.Api
dotnet user-secrets set "Anthropic:ApiKey" "your-key-here"
```

The model name lives in `appsettings.json` under `Anthropic:Model`.

**2. Start the API** (creates `docreader.db` on first run):

```bash
cd api/DocReader.Api
dotnet run
```

**3. Start the web app** in a second terminal:

```bash
cd web
npm install
npm run dev
```

Open http://localhost:5173 and click **Try the demo**, or create an account and upload a file from [`samples/`](samples). The samples work without an API key because their results are saved.

### Run the tests

```bash
dotnet test        # from the repo root: 103 xUnit tests, the model is faked
cd web && npm test # 14 Vitest tests for the landing, upload and review screens
```

## Sample documents

Every company, person and account number in [`samples/`](samples) is made up, and each file says so on the page.

| File | What it shows |
| --- | --- |
| `maplewood-invoice.pdf` | A clean invoice. All checks pass. |
| `harbourline-invoice.pdf` | Line items add to $603.00 but the subtotal says $630.00, and only 5% tax was charged. |
| `maplewood-invoice-reminder.pdf` | The same invoice number as the first one. Upload it second to see the duplicate flag. |
| `pinecrest-statement-april.pdf` | A statement that balances, with one $6,200 purchase over the default limit. |
| `pinecrest-statement-may.pdf` | The printed closing balance is $100 more than the transactions allow. |
| `bluefin-cafe-receipt.png` | A clean receipt as an image. |
| `cedar-hardware-receipt-scan.pdf` | A scanned receipt with no text layer, so the page image is sent. The total has an addition mistake. |

To rebuild them: `pip install reportlab pillow`, then `python make_samples.py` inside `samples/`.

## Security

- **Login** with ASP.NET Core Identity. The React app uses an HttpOnly, SameSite=Strict cookie, which also blocks cross-site requests.
- **Each user only sees their own documents.** Every query filters on the signed in user's id. A request for someone else's document returns 404, and there are tests for this.
- **Rate limit** on uploads (10 per minute per user by default, `RateLimits:UploadsPerMinute`).
- **Files are not kept** after processing unless the user ticks "keep file".
- **Logs** record that a file was processed (id, type, size), never its contents. Model errors log the status code only.
- **Minimum data to the model**: account and card numbers are masked, text is trimmed, and categorization sends descriptions only.
- **Secrets** stay out of the repo: user-secrets locally, App Service settings in Azure. The key never reaches the browser.
- **AI budget**: hourly caps on model calls for demo visitors and for the whole site, see [The demo](#the-demo).
- **Saved results** are only kept for samples and demo uploads (cleared nightly). A real user's extracted data is never cached, so deleting a document really deletes it.
- **CSV export** escapes cells that start with `=`, `+`, `-` or `@` so spreadsheets do not run them as formulas.
- Standard headers: `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, and HSTS in production.

## Project layout

```
api/
  DocReader.Api/
    Ai/            model client, prompts and JSON schemas
    Categories/    keyword rules and the categorizer
    Checks/        one file per check
    Controllers/   thin HTTP layer
    Data/          EF Core context and entities
    Demo/          one-click demo, sample results and the nightly reset
    Extraction/    text cleaning, parsing and retry logic
    Files/         file type detection and PDF reading
    Services/      document logic and CSV export
  DocReader.Tests/ xUnit tests
web/               React + Vite + TypeScript
samples/           demo documents
docs/              demo GIF and the Azure deploy plan
```

## Design notes

- **Why rules instead of AI for checks:** a bank needs to explain why something was flagged. A rule like "opening plus transactions must equal closing" can be read, tested and audited.
- **Why `EnsureCreated` instead of migrations:** the app supports SQLite and SQL Server, and migrations are provider specific. For a project this size, creating the schema at startup keeps things simple. Moving to migrations is the next step before real production use.
- **Known limit:** plain runs of 9 or more digits are masked before sending, so a very long invoice number is masked too.

## Deploying

See [docs/deploy-azure.md](docs/deploy-azure.md) for the Azure App Service and Azure SQL plan.

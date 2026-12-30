using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
using SalonManagement.Application;
using static SalonManagement.Api.OperationsAccess;

namespace SalonManagement.Api;

internal sealed record ExpenseImportRow(int Row, DateOnly SpentOn, string Type, long AmountMinor, string PaymentMode,
    string Recipient, string PaidBy, string Description, string Currency, string SourceSystem, string SourceId,
    DateTime? SourceCreatedAtUtc, string SourceMetadataJson, string MatchFingerprint, string ContentFingerprint,
    List<string> Errors, List<string> Warnings);

internal static class ExpenseFiles
{
    public const string Schema = "salon.expenses.v1";
    public static readonly string[] Headers = ["Date", "Type", "Amount", "Payment mode", "Recipient", "Paid by", "Description", "Expense ID", "Branch", "Currency",
        "Source system", "Source ID", "Source file", "Source row", "Source created at", "Created at", "Updated at", "Recorded by user ID", "Import batch ID", "Source metadata", "Schema version"];
    private static readonly Regex Rows = new(@"<tr\b[^>]*>(.*?)</tr\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.NonBacktracking);
    private static readonly Regex Cells = new(@"<t[dh]\b[^>]*>(.*?)</t[dh]\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.NonBacktracking);
    private static readonly Regex Tags = new(@"<[^>]*>", RegexOptions.Singleline | RegexOptions.NonBacktracking);
    private static string Key(string value) => new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public static string Fingerprint(DateOnly date, string type, long amount, string mode, string recipient, string paidBy, string currency, string? description = null) =>
        Hash(JsonSerializer.Serialize(new { date, type, amount, mode, recipient, paidBy, currency, description }));

    public static (List<ExpenseImportRow> Rows, List<string> Warnings) Parse(ExpenseFileInput input, string currency, string branchCode)
    {
        Validate(input); Choice(input.DateFormat, "DayFirst", "MonthFirst", "ISO");
        Check(Regex.IsMatch(input.SourceSystem, @"^[a-zA-Z0-9_.-]{1,80}$", RegexOptions.NonBacktracking), "Source system may contain letters, numbers, dots, underscores and hyphens.");
        Check(Encoding.UTF8.GetByteCount(input.Content) <= 2_000_000, "Import files must be at most 2 MB.");
        var content = input.Content.TrimStart('\uFEFF', ' ', '\r', '\n', '\t');
        var extension = Path.GetExtension(input.FileName).ToLowerInvariant();
        var warnings = new List<string>();
        List<Dictionary<string, string>> data;
        try
        {
            if (extension == ".json")
            {
                using var document = JsonDocument.Parse(content, new JsonDocumentOptions { MaxDepth = 12 });
                var root = document.RootElement;
                Check(root.GetProperty("schema").GetString() == Schema, "This JSON file is not a supported expense export.");
                var records = root.GetProperty("records"); Check(records.GetArrayLength() <= 5000, "Import at most 5,000 expense rows per file.");
                data = records.EnumerateArray().Select(x => x.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "")).ToList();
            }
            else
            {
                Check(extension is ".csv" or ".tsv" or ".xls" or ".html" or ".htm", "Use CSV, JSON or the legacy HTML-table .xls format. Binary XLS/XLSX files are not supported; export them as CSV first.");
                List<string[]> table;
                if (content.StartsWith('<'))
                {
                    table = Rows.Matches(content).Select(row => Cells.Matches(row.Groups[1].Value).Select(cell => WebUtility.HtmlDecode(Tags.Replace(cell.Groups[1].Value, "")).Replace('\u00A0', ' ').Trim()).ToArray()).Where(row => row.Length > 0).ToList();
                }
                else
                {
                    Check(extension is ".csv" or ".tsv", "This .xls is not an HTML-table export. Convert a binary Excel workbook to CSV first.");
                    var firstLine = content.Split('\n', 2)[0];
                    var delimiter = extension == ".tsv" || firstLine.Contains('\t') ? "\t" : firstLine.Count(x => x == ';') > firstLine.Count(x => x == ',') ? ";" : ",";
                    using var parser = new TextFieldParser(new StringReader(content)) { HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false };
                    parser.SetDelimiters(delimiter); table = [];
                    while (!parser.EndOfData) { table.Add(parser.ReadFields()!); Check(table.Count <= 5001, "Import at most 5,000 expense rows per file."); }
                }
                Check(table.Count > 0, "The file has no table or column headers.");
                var headers = table[0].Select(Clean).ToArray();
                Check(headers.Length <= 40 && headers.All(x => x.Length is > 0 and <= 100), "Use 1–40 named columns, with headers up to 100 characters.");
                Check(headers.Select(Key).Distinct().Count() == headers.Length, "Duplicate column names are not supported.");
                foreach (var required in new[] { "Date", "Type", "Amount", "Payment mode", "Recipient", "Paid by" })
                    Check(headers.Any(x => Key(x) == Key(required)), $"The required column '{required}' is missing.");
                data = [];
                foreach (var row in table.Skip(1))
                {
                    if (row.All(string.IsNullOrWhiteSpace) || (row.Length == 1 && (row[0].Equals("No result found", StringComparison.OrdinalIgnoreCase) || row[0].Equals("No data available in table", StringComparison.OrdinalIgnoreCase)))) continue;
                    Check(row.Length == headers.Length, $"Row {data.Count + 2} has {row.Length} values; expected {headers.Length}.");
                    data.Add(headers.Select((header, index) => (header, value: row[index])).ToDictionary(x => x.header, x => x.value));
                }
                Check(data.Count <= 5000, "Import at most 5,000 expense rows per file.");
                var unknown = headers.Where(x => !Headers.Any(h => Key(h) == Key(x))).ToList();
                if (unknown.Count > 0) warnings.Add($"Unmapped columns are preserved in source metadata: {string.Join(", ", unknown)}.");
                if (!headers.Any(x => Key(x) == "description")) warnings.Add("This report has no Description column. Missing descriptions will be retained as blank; add them later if available.");
            }
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or MalformedLineException or ArgumentException)
        { throw new OperationFailure(400, "The file could not be read. Check the format, headers, quoting and row values."); }
        if (data.Count == 0) warnings.Add("This file has headers but no expense records to import.");
        var fingerprint = Hash(input.Content); var rows = new List<ExpenseImportRow>(); var seen = new HashSet<string>();
        foreach (var raw in data)
        {
            Check(raw.Count <= 40 && raw.All(x => x.Key.Length <= 100 && x.Value.Length <= (Key(x.Key) == "sourcemetadata" ? 2000000 : 4000)), "A column exceeds the supported length.");
            string Get(string name) => Clean(raw.FirstOrDefault(x => Key(x.Key) == Key(name)).Value);
            string Text(string name)
            {
                var value = Get(name);
                return extension != ".json" && Get("Schema version") == Schema && (value.StartsWith("''", StringComparison.Ordinal) || value.StartsWith('\'') && IsFormula(value[1..])) ? value[1..] : value;
            }
            var errors = new List<string>(); var rowWarnings = new List<string>();
            var dateFormats = input.DateFormat == "DayFirst" ? new[] { "yyyy-MM-dd", "d/M/yyyy", "d-M-yyyy" }
                : input.DateFormat == "MonthFirst" ? ["yyyy-MM-dd", "M/d/yyyy", "M-d-yyyy"] : ["yyyy-MM-dd"];
            if (!DateOnly.TryParseExact(Get("Date"), dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) || date.Year is < 1900 or > 2100) errors.Add("Date must be a valid 1900–2100 date in the selected format.");
            var amountText = Get("Amount");
            if (amountText.StartsWith(currency + " ", StringComparison.OrdinalIgnoreCase)) amountText = amountText[(currency.Length + 1)..].Trim();
            if (currency == "INR") amountText = amountText.TrimStart('₹').Trim();
            var amountValid = Regex.IsMatch(amountText, @"^(?:\d+|\d{1,3}(?:,\d{3})+|\d{1,2}(?:,\d{2})*,\d{3})(?:\.\d{1,2})?$", RegexOptions.NonBacktracking)
                && decimal.TryParse(amountText, NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var parsed) && parsed is > 0 and <= 1000000000;
            var amount = amountValid ? decimal.Parse(amountText, NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands, CultureInfo.InvariantCulture) : 0;
            if (!amountValid) errors.Add("Amount must be positive, at most 1,000,000,000 and have at most two decimals.");
            var type = Text("Type"); var mode = Text("Payment mode"); var recipient = Text("Recipient"); var paidBy = Text("Paid by"); var description = Text("Description");
            foreach (var (name, value, max) in new[] { ("Type", type, 120), ("Payment mode", mode, 40), ("Recipient", recipient, 120) })
                if (value.Length == 0 || value.Length > max) errors.Add($"{name} is required and must be at most {max} characters.");
            if (paidBy.Length > 120) errors.Add("Paid by must be at most 120 characters.");
            if (paidBy.Length == 0) rowWarnings.Add("Paid by was not supplied in the source.");
            if (description.Length > 2000) errors.Add("Description must be at most 2000 characters.");
            if (description.Length == 0) rowWarnings.Add("Description was not supplied in the source.");
            if (Get("Currency").Length > 0 && Get("Currency") != currency) errors.Add($"Currency does not match the selected branch ({currency}).");
            if (Get("Branch").Length > 0 && Get("Branch") != branchCode)
            {
                if (input.AllowBranchRemap) rowWarnings.Add($"Mapped source branch {Get("Branch")} to selected branch {branchCode}.");
                else errors.Add("The exported branch does not match the selected branch. Explicitly enable branch mapping and preview again.");
            }
            var source = Get("Source system").Length > 0 ? Text("Source system") : input.SourceSystem;
            var sourceId = Text("Source ID"); if (sourceId.Length == 0) sourceId = Get("Expense ID");
            if (sourceId.Length == 0) sourceId = $"file-{fingerprint}-{rows.Count + 2}";
            if (!Regex.IsMatch(source, @"^[a-zA-Z0-9_.-]{1,80}$", RegexOptions.NonBacktracking) || sourceId.Length > 200 || sourceId.Any(char.IsControl)) errors.Add("Source system/ID has invalid characters or is too long.");
            if (!seen.Add(source + "\n" + sourceId)) errors.Add("Duplicate source ID within this file.");
            DateTime? sourceCreated = null;
            var originalDate = Get("Source created at").Length > 0 ? Get("Source created at") : Get("Created at");
            if (originalDate.Length > 0)
            {
                if (DateTimeOffset.TryParse(originalDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedDate)) sourceCreated = parsedDate.UtcDateTime;
                else errors.Add("Source created at must be an ISO date/time.");
            }
            var metadata = JsonSerializer.Serialize(raw);
            if (Get("Source metadata").Length > 0)
            {
                try { using var document = JsonDocument.Parse(Get("Source metadata"), new JsonDocumentOptions { MaxDepth = 8 }); Check(document.RootElement.ValueKind == JsonValueKind.Object, "Source metadata must be an object."); metadata = document.RootElement.GetRawText(); }
                catch (JsonException) { errors.Add("Source metadata must be a JSON object."); }
            }
            var minor = (long)(amount * 100);
            rows.Add(new ExpenseImportRow(rows.Count + 2, date, type, minor, mode, recipient, paidBy, description, currency, source, sourceId, sourceCreated, metadata,
                Fingerprint(date, type, minor, mode, recipient, paidBy, currency), Fingerprint(date, type, minor, mode, recipient, paidBy, currency, description), errors, rowWarnings));
        }
        return (rows, warnings);
    }

    private static bool IsFormula(string value) => value.Length > 0 && "=+-@\t\r\n".Contains(value.TrimStart(' ').FirstOrDefault());
    public static string SpreadsheetText(string value) => value.StartsWith('\'') || IsFormula(value) ? "'" + value : value;
    public static string Csv(IEnumerable<string[]> rows) => "\uFEFF" + string.Join("\r\n", rows.Select(row => string.Join(",", row.Select(value => "\"" + value.Replace("\"", "\"\"") + "\"")))) + "\r\n";
    public static string Html(IEnumerable<string[]> rows) => "<!doctype html><html><head><meta charset=\"utf-8\"></head><body><table>" +
        string.Join("", rows.Select((row, index) => "<tr>" + string.Join("", row.Select(value => index == 0 ? $"<th>{WebUtility.HtmlEncode(value)}</th>" : $"<td>{WebUtility.HtmlEncode(value)}</td>")) + "</tr>")) + "</table></body></html>";
}

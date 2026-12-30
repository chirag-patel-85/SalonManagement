using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
using SalonManagement.Application;
using static SalonManagement.Api.OperationsAccess;

namespace SalonManagement.Api;

internal sealed record ServiceImportRow(int Row, bool CategoryOnly, string Name, string Category, int DurationMinutes, decimal Price,
    decimal MembershipPrice, int RewardPoints, string Audience, bool HideOnWebsite, bool IsActive, bool CategoryActive,
    string Code, string SourceSystem, string SourceId, string Metadata, List<string> Errors, List<string> Warnings);

internal static class ServiceFiles
{
    public const string Schema = "salon.services.v1";
    public static readonly string[] Headers = ["Name", "Service for", "Category", "Duration", "Price", "Membership price", "Reward point", "Code", "Hide on website", "Active", "Category active", "Service ID", "Source system", "Source ID", "Branch", "Currency", "Source metadata", "Schema version"];
    private static string Key(string value) => new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    public static string Fingerprint(ServiceImportRow row) => ExpenseFiles.Hash(JsonSerializer.Serialize(new { row.CategoryOnly, row.Name, category = row.Category.ToUpperInvariant(), row.DurationMinutes,
        price = row.Price.ToString("0.####", CultureInfo.InvariantCulture), member = row.MembershipPrice.ToString("0.####", CultureInfo.InvariantCulture), row.RewardPoints, row.Audience, row.HideOnWebsite, row.IsActive, row.CategoryActive }));

    public static (List<ServiceImportRow> Rows, List<string> Warnings) Parse(ServiceFileInput input, string branch, string currency)
    {
        Validate(input); Check(Regex.IsMatch(input.SourceSystem, @"^[A-Za-z0-9_.-]{1,80}$", RegexOptions.NonBacktracking), "Source system has invalid characters.");
        var extension = Path.GetExtension(input.FileName).ToLowerInvariant(); var warnings = new List<string>();
        var records = new List<Dictionary<string, string>>();
        var content = input.Content.TrimStart('\uFEFF', ' ', '\n', '\r', '\t');
        try
        {
            if (extension == ".json")
            {
                using var document = JsonDocument.Parse(content, new JsonDocumentOptions { MaxDepth = 12 });
                Check(document.RootElement.GetProperty("schema").GetString() == Schema, "This JSON file is not a supported service export.");
                Check(document.RootElement.GetProperty("records").GetArrayLength() <= 5000, "Import at most 5,000 records at once.");
                records = document.RootElement.GetProperty("records").EnumerateArray().Select(row => row.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString() ?? "")).ToList();
                if (document.RootElement.TryGetProperty("categories", out var categories))
                {
                    var referenced = records.Select(x => x.GetValueOrDefault("Category", "").Trim().ToUpperInvariant()).ToHashSet();
                    foreach (var category in categories.EnumerateArray())
                    {
                        var name = category.GetProperty("name").GetString()!;
                        var metadata = category.TryGetProperty("sourceMetadata", out var sourceMetadata) && sourceMetadata.GetString() is { Length: > 2 } original ? original : category.GetRawText();
                        if (!referenced.Contains(name.Trim().ToUpperInvariant())) records.Add(new Dictionary<string, string> { ["Record type"] = "Category", ["Category"] = name, ["Category active"] = category.GetProperty("isActive").GetBoolean().ToString(), ["Source metadata"] = metadata });
                    }
                }
            }
            else
            {
                List<string[]> table;
                if (extension == ".xlsx") table = SpreadsheetTables.Read(Convert.FromBase64String(input.Content), input.SheetName);
                else if (extension is ".csv" or ".tsv")
                {
                    Check(System.Text.Encoding.UTF8.GetByteCount(content) <= 5_000_000, "Use a file no larger than 5 MB.");
                    var firstLine = content.Split('\n', 2)[0]; var delimiter = extension == ".tsv" || firstLine.Contains('\t') ? "\t" : firstLine.Count(x => x == ';') > firstLine.Count(x => x == ',') ? ";" : ",";
                    using var parser = new TextFieldParser(new StringReader(content)) { HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false }; parser.SetDelimiters(delimiter); table = [];
                    while (!parser.EndOfData) { table.Add(parser.ReadFields()!); Check(table.Count <= 5001, "Import at most 5,000 service records at once."); }
                }
                else
                {
                    Check(extension is ".xls" or ".html" && content.StartsWith('<'), "Use XLSX, CSV, JSON, or a legacy HTML-table XLS file. Binary XLS is not supported.");
                    table = Regex.Matches(content, @"<tr\b[^>]*>(.*?)</tr\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.NonBacktracking)
                        .Select(row => Regex.Matches(row.Groups[1].Value, @"<t[dh]\b[^>]*>(.*?)</t[dh]\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.NonBacktracking)
                            .Select(cell => WebUtility.HtmlDecode(Regex.Replace(cell.Groups[1].Value, @"<[^>]*>", "", RegexOptions.NonBacktracking))).ToArray()).Where(row => row.Length > 0).ToList();
                }
                Check(table.Count > 0, "No service table/header was found."); var headers = table[0].Select(Clean).ToArray();
                Check(headers.Length is >= 7 and <= 40 && headers.All(x => x.Length is > 0 and <= 100) && headers.Select(Key).Distinct().Count() == headers.Length, "Use 7–40 distinct named columns.");
                foreach (var required in Headers.Take(7)) Check(headers.Any(x => Key(x) == Key(required)), $"Missing required service column: {required}.");
                foreach (var row in table.Skip(1))
                {
                    if (row.All(string.IsNullOrWhiteSpace) || row.Length == 1 && row[0].Contains("No result", StringComparison.OrdinalIgnoreCase)) continue;
                    Check(row.Length <= headers.Length, $"Row {records.Count + 2} has more cells than the header.");
                    records.Add(headers.Select((header, i) => (header, value: i < row.Length ? row[i] : "")).ToDictionary(x => x.header, x => x.value));
                }
                var unknown = headers.Where(x => !Headers.Any(header => Key(header) == Key(x))).ToList();
                if (unknown.Count > 0) warnings.Add("Unmapped columns are preserved in source metadata: " + string.Join(", ", unknown));
                if (!headers.Any(x => Key(x) == "hideonwebsite")) warnings.Add("The source does not include website visibility. Imported services default to visible; confirm this setting before enabling a public website.");
            }
        }
        catch (Exception e) when (e is FormatException or JsonException or InvalidOperationException or KeyNotFoundException or System.IO.InvalidDataException or DocumentFormat.OpenXml.Packaging.OpenXmlPackageException or MalformedLineException or System.Xml.XmlException or ArgumentException or OverflowException)
        { throw new OperationFailure(400, "The service file could not be read. Check the format, selected worksheet and cell values."); }
        Check(records.Count <= 5000, "Import at most 5,000 records at once.");
        if (records.Count == 0) warnings.Add("The file has no service records.");
        var fileKey = ExpenseFiles.Hash(input.Content); var result = new List<ServiceImportRow>(); var sourceKeys = new HashSet<string>();
        foreach (var raw in records)
        {
            Check(raw.Count <= 40 && raw.All(x => x.Key.Length <= 100 && x.Value.Length <= (Key(x.Key) == "sourcemetadata" ? 2_000_000 : 4000)), "A service column exceeds its supported length.");
            string Get(string name)
            {
                var value = Clean(raw.FirstOrDefault(x => Key(x.Key) == Key(name)).Value);
                if (extension is ".csv" or ".tsv" or ".xls" or ".html" && raw.GetValueOrDefault("Schema version") == Schema && value.StartsWith('\'')
                    && (value.StartsWith("''", StringComparison.Ordinal) || "=+-@\t\r\n".Contains(value[1..].TrimStart(' ').FirstOrDefault()))) return value[1..];
                return value;
            }
            var errors = new List<string>(); var notes = new List<string>(); var categoryOnly = Get("Record type") == "Category";
            var name = Get("Name"); var category = Get("Category");
            if (!categoryOnly && name.Length is 0 or > 120) errors.Add("Service name is required and must be at most 120 characters.");
            if (category.Length is 0 or > 100) errors.Add("Category is required and must be at most 100 characters.");
            decimal Number(string key, decimal max)
            {
                var value = Get(key);
                if (!Regex.IsMatch(value, @"^(?:\d+|\d{1,3}(?:,\d{3})+|\d{1,2}(?:,\d{2})*,\d{3})(?:\.\d{1,4})?$", RegexOptions.NonBacktracking) || !decimal.TryParse(value, NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var parsed) || parsed > max)
                { errors.Add($"{key} must be between 0 and {max}, with at most four decimals."); return 0; }
                return parsed;
            }
            bool Boolean(string key, bool fallback)
            {
                var value = Get(key).ToLowerInvariant(); if (value.Length == 0) return fallback;
                if (value is "true" or "yes" or "1") return true; if (value is "false" or "no" or "0") return false;
                errors.Add($"{key} must be true/false or yes/no."); return fallback;
            }
            var durationText = Regex.Replace(Get("Duration"), @"\s*(?:min|minutes)\s*$", "", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);
            var duration = 0; var points = 0; var price = 0m; var memberPrice = 0m; var audience = "Everyone";
            if (!categoryOnly)
            {
                if (!int.TryParse(durationText, out duration) || duration is < 0 or > 480) errors.Add("Duration must be 0–480 whole minutes.");
                if (duration == 0) notes.Add("Zero-minute service: retained for billing; set a positive duration before scheduling.");
                price = Number("Price", 1000000); memberPrice = Number("Membership price", 1000000);
                if (!int.TryParse(Get("Reward point"), NumberStyles.Integer, CultureInfo.InvariantCulture, out points) || points is < 0 or > 1000000) errors.Add("Reward point must be a whole number from 0 to 1,000,000.");
                audience = Get("Service for") switch { "Men & Women" or "Everyone" => "Everyone", "Men" => "Men", "Women" => "Women", _ => "" };
                if (audience.Length == 0) errors.Add("Service for must be Men & Women, Everyone, Men or Women.");
            }
            var hidden = Boolean("Hide on website", false); var active = Boolean("Active", true); var categoryActive = Boolean("Category active", true);
            if (!categoryOnly && active && !categoryActive) errors.Add("An active service cannot use a deleted category.");
            if (Get("Currency").Length > 0 && Get("Currency") != currency) errors.Add($"Currency must match the selected branch ({currency}).");
            if (Get("Branch").Length > 0 && Get("Branch") != branch)
            {
                if (input.AllowBranchRemap) notes.Add($"Mapped branch {Get("Branch")} to {branch}."); else errors.Add("Source branch differs. Enable explicit branch mapping and preview again.");
            }
            var source = Get("Source system").Length > 0 ? Get("Source system") : input.SourceSystem;
            var sourceId = Get("Source ID").Length > 0 ? Get("Source ID") : Get("Service ID");
            if (sourceId.Length == 0) { sourceId = $"file-{fileKey}-{result.Count + 2}"; }
            var code = Get("Code").ToUpperInvariant();
            if (code.Length == 0 && !categoryOnly) code = "IMP-" + ExpenseFiles.Hash(source + "|" + sourceId)[..20];
            if (!categoryOnly && !Regex.IsMatch(code, @"^[A-Z0-9_-]{1,30}$", RegexOptions.NonBacktracking)) errors.Add("Code must contain 1–30 letters, digits, hyphens or underscores.");
            if (!Regex.IsMatch(source, @"^[A-Za-z0-9_.-]{1,80}$", RegexOptions.NonBacktracking) || sourceId.Length > 200 || sourceId.Any(char.IsControl)) errors.Add("Source system/ID is invalid.");
            if (!categoryOnly && !sourceKeys.Add(source + "|" + sourceId)) errors.Add("Duplicate source ID in this file.");
            var metadata = Get("Source metadata");
            if (metadata.Length == 0) metadata = JsonSerializer.Serialize(raw);
            else { try { using var document = JsonDocument.Parse(metadata, new JsonDocumentOptions { MaxDepth = 8 }); if (document.RootElement.ValueKind != JsonValueKind.Object) errors.Add("Source metadata must be an object."); } catch (JsonException) { errors.Add("Source metadata is invalid JSON."); } }
            result.Add(new ServiceImportRow(result.Count + 2, categoryOnly, name, category, duration, price, memberPrice, points, audience, hidden, active, categoryActive, code, source, sourceId, metadata, errors, notes));
        }
        if (result.Any(x => x.SourceId.StartsWith("file-", StringComparison.Ordinal))) warnings.Add("The source has no stable service IDs/codes. Generated import codes are retained; review matches when importing overlapping files. Repeated service names across categories are kept separately.");
        return (result, warnings);
    }
}

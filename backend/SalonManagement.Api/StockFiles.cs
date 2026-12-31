using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
using SalonManagement.Application;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal sealed record StockRow(int Row, string Name, decimal PackSize, string Unit, decimal Quantity, long Price,
    long? PurchasePrice, string Lot, DateOnly? Expiry, string SourceSystem, string SourceId, string Metadata, List<string> Errors, long? LotSalePrice = null);

internal static class StockFiles
{
    public const string Schema = "salon.stock.v1";
    public static readonly string[] Headers = ["Product name", "Quantity", "Pack size", "Unit", "Sale price", "Purchase price", "Lot no", "Expiry date", "Source system", "Source ID", "Branch", "Currency", "Source metadata", "Schema version", "Lot sale price"];
    static string Key(string value) => new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public static string Fingerprint(StockRow r) {
        var original = JsonSerializer.Serialize(new { r.Name, r.PackSize, r.Unit, r.Quantity, r.Price, r.PurchasePrice, r.Lot, r.Expiry, r.Metadata });
        return Hash(r.LotSalePrice == null ? original : original + "|lot-sale=" + r.LotSalePrice);
    }
    public static List<StockRow> Parse(StockFileInput input, string branch, string currency)
    {
        Validate(input); Check(Regex.IsMatch(input.SourceSystem, "^[A-Za-z0-9_.-]{1,80}$"), "Use a source system of letters, digits, dot, dash or underscore.");
        List<Dictionary<string, string>> records;
        try
        {
            var ext = Path.GetExtension(input.FileName).ToLowerInvariant();
            if (ext == ".json") {
                Check(Encoding.UTF8.GetByteCount(input.Content) <= 5000000, "Use a file no larger than 5 MB.");
                using var doc = JsonDocument.Parse(input.Content, new JsonDocumentOptions { MaxDepth = 10 });
                Check(doc.RootElement.GetProperty("schema").GetString() == Schema, "Use a versioned stock JSON export.");
                records = doc.RootElement.GetProperty("records").EnumerateArray().Select(x => x.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "")).ToList();
            } else {
                List<string[]> table;
                if (ext == ".xlsx") table = SpreadsheetTables.Read(Convert.FromBase64String(input.Content), input.SheetName ?? "", true);
                else {
                    Check(ext is ".csv" or ".tsv", "Use XLSX, CSV/TSV or versioned JSON."); Check(Encoding.UTF8.GetByteCount(input.Content) <= 5000000, "Use a file no larger than 5 MB.");
                    using var parser = new TextFieldParser(new StringReader(input.Content.TrimStart('\uFEFF'))) { HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false };
                    parser.SetDelimiters(ext == ".tsv" ? "\t" : ","); table = [];
                    while (!parser.EndOfData) { table.Add(parser.ReadFields()!); Check(table.Count <= 5001, "Import at most 5,000 rows."); }
                }
                Check(table.Count > 1 && table[0].Length is >= 2 and <= 30, "Include a header and 1–5,000 stock rows, using 2–30 columns.");
                var headers = table[0].Select(x => x.Trim()).ToArray(); Check(headers.All(x => x.Length > 0) && headers.Select(Key).Distinct().Count() == headers.Length, "Use distinct non-empty headers.");
                Check(headers.Any(x => Key(x) == "productname") && headers.Any(x => Key(x) is "quantity" or "availableinstock" or "pendinginstock"), "Product name and Quantity / Available in stock / Pending in stock columns are required.");
                records = table.Skip(1).Where(x => x.Any(v => !string.IsNullOrWhiteSpace(v))).Select(row => {
                    Check(row.Length <= headers.Length, "A row has more values than headers.");
                    return headers.Select((h, i) => (h, v: i < row.Length ? row[i] : "")).ToDictionary(x => x.h, x => x.v);
                }).ToList();
            }
        }
        catch (OperationFailure) { throw; }
        catch (Exception e) when (e is FormatException or JsonException or InvalidDataException or System.Xml.XmlException or ArgumentException or KeyNotFoundException or InvalidOperationException or MalformedLineException or DocumentFormat.OpenXml.Packaging.OpenXmlPackageException) { throw new OperationFailure(400, "The file could not be read. Use the stock sample or a supported export."); }
        Check(records.Count is >= 1 and <= 5000, "Import 1–5,000 rows.");
        var rows = new List<StockRow>();
        foreach (var (record, index) in records.Select((r, i) => (r, i))) {
            var errors = new List<string>();
            Check(record.Count <= 30 && record.Keys.All(k => k.Length > 0) && record.Keys.Select(Key).Distinct().Count() == record.Count, "Use distinct stock headers with at most 30 columns.");
            var normalized = record.ToDictionary(x => Key(x.Key), x => x.Value.Trim());
            string Get(params string[] keys) => keys.Select(Key).Select(k => normalized.GetValueOrDefault(k)).FirstOrDefault(v => !string.IsNullOrEmpty(v)) ?? "";
            var native = Get("Schema version") == Schema;
            if (native && Path.GetExtension(input.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase)) {
                foreach (var k in normalized.Keys.ToArray()) if (normalized[k].StartsWith('\'')) normalized[k] = normalized[k][1..];
            }
            decimal Number(string text, string label, decimal max = 1000000000m) {
                if (!Regex.IsMatch(text, @"^\d+(\.\d+)?$|^\d{1,3}(,\d{3})+(\.\d+)?$") || !decimal.TryParse(text.Replace(",", ""), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) || value < 0 || value > max) { errors.Add($"{label}: enter a non-negative number up to {max}."); return 0; } return value;
            }
            var name = Get("Product name"); if (name.Length is < 1 or > 300) errors.Add("Product name is required, up to 300 characters.");
            var quantityText = Get("Quantity", "Available in stock", "Pending in stock"); var packText = Get("Pack size"); var unit = Get("Unit");
            var packed = Regex.Match(quantityText, @"^(?<quantity>[\d,.]+)\s*\((?<total>[\d,.]+)\s+(?<unit>[^)]+)\)$");
            decimal quantity;
            if (packed.Success) { quantity = Number(packed.Groups["quantity"].Value, "Quantity"); var total = Number(packed.Groups["total"].Value, "Total pack quantity", 1000000000000m); unit = packed.Groups["unit"].Value.Trim(); if (packText.Length == 0 && quantity > 0) packText = decimal.Round(total / quantity, 12).ToString(CultureInfo.InvariantCulture); }
            else quantity = Number(quantityText, "Quantity", 1000000000m);
            var pack = packText.Length > 0 ? Number(packText, "Pack size") : 0;
            if (decimal.Round(quantity, 12) != quantity) errors.Add("Quantity supports at most twelve decimal places.");
            if (decimal.Round(pack, 12) != pack || unit.Length > 20 || (pack > 0 && unit.Length == 0)) errors.Add("Pack size needs a unit and supports twelve decimal places; unit is at most 20 characters.");
            var price = Number(Get("Sale price"), "Sale price"); if (decimal.Round(price, 2) != price) errors.Add("Sale price supports two decimal places.");
            var purchaseText = Get("Purchase price"); decimal? purchase = purchaseText.Length > 0 ? Number(purchaseText, "Purchase price") : null; if (purchase is not null && decimal.Round(purchase.Value, 2) != purchase) errors.Add("Purchase price supports two decimal places.");
            var expiryText = Get("Expiry date"); DateOnly? expiry = null;
            if (expiryText.Length > 0) { if (DateOnly.TryParseExact(expiryText, ["yyyy-MM-dd", "dd-MM-yyyy", "dd-MMM-yyyy", "d-MMM-yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) && date.Year >= 1900) expiry = date; else errors.Add("Expiry date must be YYYY-MM-DD or a day-first date."); }
            if (Get("Branch").Length > 0 && Get("Branch") != branch && !input.AllowBranchRemap) errors.Add("Source branch differs; explicitly map it to the selected branch.");
            if (Get("Currency").Length > 0 && Get("Currency") != currency) errors.Add("Source currency differs from the branch currency.");
            var system = Get("Source system"); if (system.Length == 0) system = input.SourceSystem;
            var source = Get("Source ID"); var lot = Get("Lot no", "Lot number");
            if (source.Length == 0) source = "opening-" + Hash(name.ToUpperInvariant() + "|" + lot + "|" + expiry?.ToString("yyyy-MM-dd"));
            if (!Regex.IsMatch(system, "^[A-Za-z0-9_.-]{1,80}$") || source.Length > 200 || lot.Length > 100) errors.Add("Source or lot identifiers exceed supported limits.");
            var metadata = Get("Source metadata"); if (metadata.Length == 0) metadata = JsonSerializer.Serialize(record);
            try { using var doc = JsonDocument.Parse(metadata, new JsonDocumentOptions { MaxDepth = 10 }); if (doc.RootElement.ValueKind != JsonValueKind.Object || metadata.Length > 20000) errors.Add("Source metadata must be a JSON object up to 20,000 characters."); } catch (JsonException) { errors.Add("Invalid source metadata JSON."); }
            var lotSaleText = Get("Lot sale price"); decimal? lotSale = lotSaleText.Length > 0 ? Number(lotSaleText, "Lot sale price") : null;
            if (lotSale != null && decimal.Round(lotSale.Value, 2) != lotSale) errors.Add("Lot sale price supports two decimal places.");
            rows.Add(new StockRow(index + 2, name, pack, unit.ToUpperInvariant(), quantity, (long)decimal.Round(price * 100), purchase is null ? null : (long)decimal.Round(purchase.Value * 100), lot, expiry, system, source, metadata, errors, lotSale == null ? null : (long)decimal.Round(lotSale.Value * 100)));
        }
        var seen = new HashSet<string>(); foreach (var row in rows) if (!seen.Add(row.SourceSystem + "|" + row.SourceId)) row.Errors.Add("Duplicate source identity within this file.");
        return rows;
    }
    public static string Csv(string[] headers, IEnumerable<string[]> rows) {
        static string Cell(string s) => "\"" + ((s.StartsWith('\'') || "=+-@\t\r\n".Contains(s.TrimStart(' ').FirstOrDefault())) ? "'" : "") + s.Replace("\"", "\"\"") + "\"";
        return string.Join(',', headers.Select(Cell)) + "\r\n" + string.Join("\r\n", rows.Select(r => string.Join(',', r.Select(Cell))));
    }
}

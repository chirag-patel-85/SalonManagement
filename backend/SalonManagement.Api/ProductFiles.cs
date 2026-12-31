using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
using SalonManagement.Application;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal sealed record ProductRow(int Row, ProductInput Input, string SourceSystem, string SourceId, string Metadata,
    bool HasBarcode, bool HasReward, bool HasActive, bool Native, bool HasMrp, List<string> Errors, Guid? TargetId = null, Guid? TargetVersion = null, bool UpdateMatched = false);
internal static class ProductFiles
{
    public const string Schema = "salon.products.v1";
    public static readonly string[] Headers = ["Product name", "MRP", "Volume", "Unit", "Reward points", "Barcode", "Sale price", "Active", "Source system", "Source ID", "Branch", "Currency", "Source metadata", "Schema version"];
    public static readonly string[] TemplateHeaders = ["Product name", "Sale price", "Volume", "Unit", "MRP", "Barcode", "Reward points"];
    static string Key(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    public static List<ProductRow> Parse(ProductFileInput input, string branch, string currency) {
        Validate(input); Check(Regex.IsMatch(input.SourceSystem, "^[A-Za-z0-9_.-]{1,80}$"), "Use a source system of letters, digits, dot, dash or underscore.");
        var ext = Path.GetExtension(input.FileName).ToLowerInvariant(); List<Dictionary<string, string>> records;
        try {
            if (ext == ".json") {
                Check(Encoding.UTF8.GetByteCount(input.Content) <= 5000000, "Use a file no larger than 5 MB."); using var doc = JsonDocument.Parse(input.Content, new JsonDocumentOptions { MaxDepth = 10 }); Check(doc.RootElement.GetProperty("schema").GetString() == Schema, "Use a versioned product JSON export.");
                records = doc.RootElement.GetProperty("records").EnumerateArray().Select(x => x.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "")).ToList();
            } else {
                List<string[]> table;
                if (ext == ".xlsx") table = SpreadsheetTables.Read(Convert.FromBase64String(input.Content), input.SheetName ?? "", true);
                else {
                    Check(ext is ".csv" or ".tsv", "Use XLSX, CSV/TSV or versioned product JSON."); Check(Encoding.UTF8.GetByteCount(input.Content) <= 5000000, "Use a file no larger than 5 MB.");
                    using var p = new TextFieldParser(new StringReader(input.Content.TrimStart('\uFEFF'))) { HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false }; p.SetDelimiters(ext == ".tsv" ? "\t" : ","); table = [];
                    while (!p.EndOfData) { table.Add(p.ReadFields()!); Check(table.Count <= 5001, "Import at most 5,000 rows."); }
                }
                Check(table.Count > 1 && table[0].Length is >= 4 and <= 30, "Include a header and product rows with 4–30 columns."); var headers = table[0].Select(x => x.Trim()).ToArray();
                Check(headers.All(x => x.Length > 0) && headers.Select(Key).Distinct().Count() == headers.Length, "Use distinct non-empty headers.");
                records = table.Skip(1).Where(r => r.Any(v => !string.IsNullOrWhiteSpace(v))).Select(row => { Check(row.Length <= headers.Length, "A row contains more values than headers."); return headers.Select((h, i) => (h, v: i < row.Length ? row[i] : "")).ToDictionary(x => x.h, x => x.v); }).ToList();
            }
        } catch (OperationFailure) { throw; }
        catch (Exception e) when (e is FormatException or JsonException or InvalidDataException or System.Xml.XmlException or ArgumentException or KeyNotFoundException or InvalidOperationException or MalformedLineException or DocumentFormat.OpenXml.Packaging.OpenXmlPackageException) { throw new OperationFailure(400, "The product file could not be read. Use the sample or a supported export."); }
        Check(records.Count is >= 1 and <= 5000, "Import 1–5,000 product records."); var rows = new List<ProductRow>();
        foreach (var (record, index) in records.Select((r, i) => (r, i))) {
            Check(record.Count <= 30 && record.Keys.Select(Key).Distinct().Count() == record.Count, "Use distinct headers with at most 30 columns."); var r = record.ToDictionary(x => Key(x.Key), x => x.Value.Trim()); var errors = new List<string>();
            string Get(params string[] keys) => keys.Select(Key).Select(k => r.GetValueOrDefault(k)).FirstOrDefault(v => !string.IsNullOrEmpty(v)) ?? "";
            bool Has(params string[] keys) => keys.Any(k => r.ContainsKey(Key(k)));
            var native = Get("Schema version") == Schema;
            if (native && ext == ".csv") foreach (var k in r.Keys.ToArray()) if (r[k].StartsWith('\'')) r[k] = r[k][1..];
            decimal? Number(string text, string label, int precision = 2, bool optional = false) {
                if (text.Length == 0 && optional) return null;
                if (!Regex.IsMatch(text, @"^\d+(\.\d+)?$|^\d{1,3}(,\d{3})+(\.\d+)?$") || !decimal.TryParse(text.Replace(",", ""), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) || v > 1000000000m || decimal.Round(v, precision) != v) { errors.Add($"{label}: use a non-negative number up to 1,000,000,000 with at most {precision} decimal places."); return null; } return v;
            }
            var name = Get("Product name", "Name"); var mrp = Number(Get("MRP"), "MRP", optional: true); var volumeText = Get("Volume", "Pack size"); var unit = Get("Unit");
            var combined = Regex.Match(volumeText, @"^(?<size>[\d,.]+)\s+(?<unit>[A-Za-z]+)$"); if (combined.Success) { volumeText = combined.Groups["size"].Value; if (unit.Length == 0) unit = combined.Groups["unit"].Value; }
            var volume = Number(volumeText, "Volume", 12) ?? 0; var sale = Number(Get("Sale price"), "Sale price", optional: true);
            if (mrp == null && sale == null && !native) errors.Add("Enter MRP or Sale price. These are separate fields; at least one price is required.");
            var reward = Number(Get("Reward points", "Reward points on purchase", "Reward"), "Reward points", 0, true) ?? 0;
            var active = true; if (Get("Active").Length > 0 && !bool.TryParse(Get("Active"), out active)) errors.Add("Active must be true or false.");
            var profile = new ProductInput(name, mrp, volume, ProductEndpoints.Unit(unit), Get("Barcode"), (int)reward, sale, active);
            try { ProductEndpoints.ValidateProfile(profile, allowUnknown: native || mrp == null && sale != null);
                if (!native) { Check(volume > 0, "Volume must be greater than zero; correct unknown/zero source volumes before importing."); Check(ProductEndpoints.Units.Contains(profile.Unit), "Choose a supported unit."); } } catch (OperationFailure e) { errors.Add(e.Message); }
            var sourceSystem = Get("Source system"); if (sourceSystem.Length == 0) sourceSystem = input.SourceSystem; var sourceId = Get("Source ID", "Id"); if (sourceId.Length == 0) sourceId = "product-" + StockFiles.Hash(name.ToUpperInvariant() + "|" + volume.ToString("0.############", CultureInfo.InvariantCulture) + "|" + profile.Unit);
            if (!Regex.IsMatch(sourceSystem, "^[A-Za-z0-9_.-]{1,80}$") || sourceId.Length > 200) errors.Add("Source identifiers exceed supported limits.");
            if (Get("Branch").Length > 0 && Get("Branch") != branch && !input.AllowBranchRemap) errors.Add("Source branch differs; explicitly map it to this branch."); if (Get("Currency").Length > 0 && Get("Currency") != currency) errors.Add("Source currency differs from this branch.");
            var metadata = Get("Source metadata"); if (metadata.Length == 0) metadata = JsonSerializer.Serialize(record);
            try { using var doc = JsonDocument.Parse(metadata, new JsonDocumentOptions { MaxDepth = 10 }); if (doc.RootElement.ValueKind != JsonValueKind.Object || metadata.Length > 20000) errors.Add("Source metadata must be an object up to 20,000 characters."); } catch (JsonException) { errors.Add("Invalid source metadata JSON."); }
            rows.Add(new ProductRow(index + 2, profile, sourceSystem, sourceId, metadata, Has("Barcode"), Has("Reward points", "Reward points on purchase", "Reward"), Has("Active"), native, native || Get("MRP").Length > 0, errors, UpdateMatched: input.UpdateMatched));
        }
        var keys = new HashSet<string>(); var names = new HashSet<string>(); var codes = new HashSet<string>();
        foreach (var row in rows) { if (!keys.Add(row.SourceSystem + "|" + row.SourceId) || !names.Add(row.Input.Name.ToUpperInvariant())) row.Errors.Add("Duplicate source identity or product name in this file."); if (row.Input.Barcode.Length > 0 && !codes.Add(row.Input.Barcode.ToUpperInvariant())) row.Errors.Add("Duplicate barcode in this file."); }
        return rows;
    }
}

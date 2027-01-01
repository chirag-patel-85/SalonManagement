using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
using SalonManagement.Application;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal sealed record VendorRow(int Row, VendorInput Input, string SourceSystem, string SourceId, string Metadata,
    bool HasEmail, bool HasAddress, bool HasGst, bool HasCompany, bool HasActive, List<string> Errors,
    Guid? TargetId = null, Guid? TargetVersion = null, bool UpdateMatched = false);
internal static class VendorFiles
{
    public const string Schema = "salon.vendors.v1";
    public static readonly string[] Headers = ["Vendor name", "Contact number", "Email", "Address", "GST number", "Company details", "Active", "Source system", "Source ID", "Branch", "Source metadata", "Schema version"];
    public static readonly string[] TemplateHeaders = ["Vendor name", "Contact number", "Email", "Address", "GST number", "Company details"];
    static string Key(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    public static List<VendorRow> Parse(VendorFileInput input, string branch) {
        Validate(input); Check(Regex.IsMatch(input.SourceSystem, "^[A-Za-z0-9_.-]{1,80}$"), "Use a source system of letters, digits, dot, dash or underscore.");
        var ext = Path.GetExtension(input.FileName).ToLowerInvariant(); List<Dictionary<string, string>> records;
        try {
            if (ext == ".json") {
                Check(Encoding.UTF8.GetByteCount(input.Content) <= 5000000, "Use a file no larger than 5 MB."); using var doc = JsonDocument.Parse(input.Content, new JsonDocumentOptions { MaxDepth = 10 }); Check(doc.RootElement.GetProperty("schema").GetString() == Schema, "Use a versioned vendor JSON export.");
                records = doc.RootElement.GetProperty("records").EnumerateArray().Select(x => x.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "")).ToList();
            } else {
                List<string[]> table;
                if (ext == ".xlsx") table = SpreadsheetTables.Read(Convert.FromBase64String(input.Content), input.SheetName ?? "", true);
                else {
                    Check(ext is ".csv" or ".tsv", "Use XLSX, CSV/TSV or versioned vendor JSON."); Check(Encoding.UTF8.GetByteCount(input.Content) <= 5000000, "Use a file no larger than 5 MB.");
                    using var p = new TextFieldParser(new StringReader(input.Content.TrimStart('\uFEFF'))) { HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false }; p.SetDelimiters(ext == ".tsv" ? "\t" : ","); table = [];
                    while (!p.EndOfData) { table.Add(p.ReadFields()!); Check(table.Count <= 5001, "Import at most 5,000 vendors."); }
                }
                Check(table.Count > 1 && table[0].Length is >= 2 and <= 30, "Include a header and vendor records with 2–30 columns."); var headers = table[0].Select(x => x.Trim()).ToArray();
                var blank = headers.Select((h, i) => (h, i)).Where(x => x.h.Length == 0).Select(x => x.i).ToHashSet();
                Check(table.Skip(1).All(row => blank.All(i => i >= row.Length || string.IsNullOrWhiteSpace(row[i]))), "An unnamed column contains data. Add its header before importing.");
                Check(headers.Where(x => x.Length > 0).Select(Key).Distinct().Count() == headers.Count(x => x.Length > 0), "Use distinct vendor headers.");
                records = table.Skip(1).Where(r => r.Any(v => !string.IsNullOrWhiteSpace(v))).Select(row => { Check(row.Length <= headers.Length, "A row contains more values than headers."); return headers.Select((h, i) => (h, v: i < row.Length ? row[i] : "")).Where(x => x.h.Length > 0).ToDictionary(x => x.h, x => x.v); }).ToList();
            }
        } catch (OperationFailure) { throw; }
        catch (Exception e) when (e is FormatException or JsonException or InvalidDataException or System.Xml.XmlException or ArgumentException or KeyNotFoundException or InvalidOperationException or MalformedLineException or DocumentFormat.OpenXml.Packaging.OpenXmlPackageException) { throw new OperationFailure(400, "The vendor file could not be read. Use the sample or a supported export."); }
        Check(records.Count is >= 1 and <= 5000, "Import 1–5,000 vendor records."); var rows = new List<VendorRow>();
        foreach (var (record, i) in records.Select((r, i) => (r, i))) {
            Check(record.Count <= 30 && record.Keys.All(k => k.Length > 0) && record.Keys.Select(Key).Distinct().Count() == record.Count, "Use distinct vendor column names."); var r = record.ToDictionary(x => Key(x.Key), x => x.Value.Trim()); var errors = new List<string>();
            string Get(params string[] keys) => keys.Select(Key).Select(k => r.GetValueOrDefault(k)).FirstOrDefault(v => !string.IsNullOrEmpty(v)) ?? "";
            bool Has(params string[] keys) => keys.Any(k => r.ContainsKey(Key(k)));
            if (Get("Schema version") == Schema && ext == ".csv") foreach (var k in r.Keys.ToArray()) if (r[k].StartsWith('\'')) r[k] = r[k][1..];
            var active = true; if (Get("Active").Length > 0 && !bool.TryParse(Get("Active"), out active)) errors.Add("Active must be true or false.");
            var profile = new VendorInput(Get("Vendor name", "Name", "Product vendor name"), Get("Contact number", "Contact", "Phone", "Phone number"), Get("Email", "Email address"), Get("Address"), Get("GST number", "GST"), Get("Company details", "Company"), active);
            string phone = ""; try { VendorEndpoints.ValidateProfile(profile); phone = Phone(profile.Phone); } catch (OperationFailure e) { errors.AddRange(e.FieldErrors?.Values.SelectMany(x => x) ?? [e.Message]); }
            var system = Get("Source system"); if (system.Length == 0) system = input.SourceSystem; var source = Get("Source ID", "Id"); if (source.Length == 0) source = "contact-" + phone;
            if (!Regex.IsMatch(system, "^[A-Za-z0-9_.-]{1,80}$") || source.Length > 200) errors.Add("Source identifiers exceed supported limits.");
            if (Get("Branch").Length > 0 && Get("Branch") != branch && !input.AllowBranchRemap) errors.Add("Source branch differs; explicitly map it to the selected branch.");
            var metadata = Get("Source metadata"); if (metadata.Length == 0) metadata = JsonSerializer.Serialize(record);
            try { using var doc = JsonDocument.Parse(metadata, new JsonDocumentOptions { MaxDepth = 10 }); if (doc.RootElement.ValueKind != JsonValueKind.Object || metadata.Length > 20000) errors.Add("Source metadata must be a JSON object up to 20,000 characters."); } catch (JsonException) { errors.Add("Invalid source metadata JSON."); }
            rows.Add(new VendorRow(i + 2, profile, system, source, metadata, Has("Email", "Email address"), Has("Address"), Has("GST number", "GST"), Has("Company details", "Company"), Has("Active"), errors, UpdateMatched: input.UpdateMatched));
        }
        var contacts = new HashSet<string>(); var sources = new HashSet<string>();
        foreach (var row in rows) { if (!sources.Add(row.SourceSystem + "|" + row.SourceId)) row.Errors.Add("Duplicate source identity in this file."); if (row.Errors.Count == 0 && !contacts.Add(Phone(row.Input.Phone))) row.Errors.Add("Duplicate contact number in this file."); }
        return rows;
    }
}

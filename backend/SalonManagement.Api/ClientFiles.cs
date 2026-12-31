using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
using SalonManagement.Application;
using SalonManagement.Domain;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal sealed record ClientImportRow(int Row, ClientInput Profile, string ClientCode, string InviteCode, string SourceSystem, string SourceId,
    DateOnly? FirstVisit, DateOnly? LastVisit, string LastServices, string LastProviders, decimal? LastBillAmount, int Points,
    string Metadata, List<string> Errors, List<string> Warnings);
internal static class ClientFiles
{
    public const string Schema = "salon.clients.v1";
    public static readonly string[] Headers = ["Id", "Name", "Contact number", "Your Invite Code", "First visit", "Last visit", "Last service", "Last service provider", "Last bill amount", "Gender", "Points", "Email", "Source", "Address", "Date of birth", "Anniversary", "Notes", "Assigned employee ID", "Assigned to", "Active", "Client code", "Source system", "Source ID", "Branch", "Currency", "Source metadata", "Imported first visit", "Imported last visit", "Imported last service", "Imported last provider", "Imported last bill amount", "Schema version"];
    internal static readonly string[] TemplateHeaders = ["Client name", "Contact number", "Date of birth", "Anniversary", "Gender", "Email", "Source", "Address"];
    private static string Key(string value) => new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))[..28];
    private static string Iso(DateOnly? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
    public static ClientImportRow FromClient(Client c, int row = 0) => new(row,
        new ClientInput(c.Name, c.Phone, c.Email, c.Address, c.Gender, c.Source, c.DateOfBirth, c.Anniversary, c.Notes, c.IsActive, AssignedEmployeeId: c.AssignedEmployeeId),
        c.ClientCode, c.InviteCode, c.SourceSystem, c.SourceRecordId ?? c.Id.ToString(), c.ImportedFirstVisit, c.ImportedLastVisit, c.ImportedLastServices, c.ImportedLastProviders, c.ImportedLastBillAmount, c.ImportedPoints, c.SourceMetadataJson, [], []);
    public static string Fingerprint(ClientImportRow row) => JsonSerializer.Serialize(new { row.Profile, row.ClientCode, row.InviteCode, row.FirstVisit, row.LastVisit, row.LastServices, row.LastProviders, amount = row.LastBillAmount?.ToString("0.####", CultureInfo.InvariantCulture), row.Points, row.Metadata });
    public static Dictionary<string, string> Export(ClientDisplay row, string branch, string currency)
    {
        var c = row.Client;
        var values = new[] { ClientEndpoints.Reference(c), c.Name, c.Phone, c.InviteCode, Iso(row.FirstVisit), Iso(row.LastVisit), row.LastServices, row.LastProviders, row.LastBillAmount?.ToString("0.####", CultureInfo.InvariantCulture) ?? "", c.Gender, c.ImportedPoints.ToString(CultureInfo.InvariantCulture), c.Email, c.Source, c.Address, Iso(c.DateOfBirth), Iso(c.Anniversary), c.Notes, c.AssignedEmployeeId?.ToString() ?? "", c.AssignedEmployee?.Name ?? "", c.IsActive.ToString(), c.ClientCode, c.SourceSystem, c.SourceRecordId ?? c.Id.ToString(), branch, currency, c.SourceMetadataJson, Iso(c.ImportedFirstVisit), Iso(c.ImportedLastVisit), c.ImportedLastServices, c.ImportedLastProviders, c.ImportedLastBillAmount?.ToString("0.####", CultureInfo.InvariantCulture) ?? "", Schema };
        return Headers.Zip(values).ToDictionary(x => x.First, x => x.Second);
    }
    public static string Csv(IEnumerable<Dictionary<string, string>> records)
    {
        static string Cell(string value, bool escape)
        {
            if (escape && (value.StartsWith('\'') || "=+-@\t\r\n".Contains(value.TrimStart(' ').FirstOrDefault()))) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return string.Join(',', Headers.Select(x => Cell(x, false))) + "\r\n" + string.Join("\r\n", records.Select(row => string.Join(',', Headers.Select(h => Cell(row[h], true)))));
    }
    public static (List<ClientImportRow> Rows, List<string> Warnings) Parse(ClientFileInput input, string branch, string currency, DateOnly today)
    {
        Validate(input); Choice(input.PhoneRule, "TenDigits", "International"); Check(Regex.IsMatch(input.SourceSystem, "^[A-Za-z0-9_.-]{1,80}$"), "Source system contains invalid characters.");
        var extension = Path.GetExtension(input.FileName).ToLowerInvariant(); var records = new List<Dictionary<string, string>>();
        var warnings = new List<string> { "Client imports do not create invoices, appointments, loyalty transactions or message consent. Historical labels and points remain source snapshots.", "A supplied report may contain only one page. Reconcile its row count with a complete source export before migration." };
        try
        {
            if (extension == ".json")
            {
                Check(Encoding.UTF8.GetByteCount(input.Content) <= 5000000, "Use a file no larger than 5 MB."); using var doc = JsonDocument.Parse(input.Content, new JsonDocumentOptions { MaxDepth = 12 }); Check(doc.RootElement.GetProperty("schema").GetString() == Schema, "Use a versioned client JSON export.");
                records = doc.RootElement.GetProperty("records").EnumerateArray().Select(x => x.EnumerateObject().ToDictionary(v => v.Name, v => v.Value.GetString() ?? "")).ToList();
            }
            else
            {
                List<string[]> table;
                if (extension == ".xlsx") table = SpreadsheetTables.Read(Convert.FromBase64String(input.Content), input.SheetName ?? "", true);
                else
                {
                    Check(extension is ".csv" or ".tsv", "Use XLSX, CSV/TSV or a versioned client JSON backup."); Check(Encoding.UTF8.GetByteCount(input.Content) <= 5000000, "Use a file no larger than 5 MB.");
                    using var parser = new TextFieldParser(new StringReader(input.Content.TrimStart('\uFEFF'))) { HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false }; parser.SetDelimiters(extension == ".tsv" ? "\t" : ","); table = []; while (!parser.EndOfData) { table.Add(parser.ReadFields()!); Check(table.Count <= 5001, "Import at most 5,000 data rows."); }
                }
                Check(table.Count > 0, "No client header was found."); var headers = table[0].Select(x => x.Trim()).ToArray(); Check(headers.Length is >= 2 and <= 40, "Use 2–40 columns.");
                var blank = headers.Select((value, index) => (value, index)).Where(x => x.value.Length == 0).Select(x => x.index).ToHashSet();
                Check(table.Skip(1).All(row => blank.All(index => index >= row.Length || string.IsNullOrWhiteSpace(row[index]))), "An unnamed column contains data. Give it a header before importing.");
                Check(headers.Where(x => x.Length > 0).Select(Key).Distinct().Count() == headers.Count(x => x.Length > 0), "Column names must be distinct.");
                records = table.Skip(1).Where(x => x.Any(value => !string.IsNullOrWhiteSpace(value))).Select(row => headers.Select((h, index) => (h, value: index < row.Length ? row[index] : "")).Where(x => x.h.Length > 0).ToDictionary(x => x.h, x => x.value)).ToList();
            }
        }
        catch (OperationFailure) { throw; }
        catch (Exception e) when (e is FormatException or JsonException or InvalidOperationException or KeyNotFoundException or System.IO.InvalidDataException or System.Xml.XmlException or MalformedLineException or ArgumentException or DocumentFormat.OpenXml.Packaging.OpenXmlPackageException)
        { throw new OperationFailure(400, "The client file could not be read. Check its format, worksheet and column values."); }
        Check(records.Count <= 5000, "Import at most 5,000 rows."); Check(records.Count == 0 || records[0].Keys.Any(x => Key(x) is "name" or "clientname") && records[0].Keys.Any(x => Key(x) is "contactnumber" or "phone" or "contact"), "Client name and Contact number columns are required.");
        if (records.Count > 0 && !records[0].Keys.Any(x => Key(x) == "email")) warnings.Add("This report omits email, address, source, birth/anniversary and assignment details. Missing values stay empty/unassigned; source defaults to Legacy import.");
        var result = new List<ClientImportRow>(); var sequence = 1;
        foreach (var raw in records)
        {
            var errors = new List<string>(); var notes = new List<string>(); var canonical = raw.GetValueOrDefault("Schema version") == Schema || extension == ".json";
            string Get(params string[] names)
            {
                var value = raw.FirstOrDefault(x => names.Any(name => Key(name) == Key(x.Key))).Value?.Trim() ?? "";
                if (canonical && extension is ".csv" or ".tsv" && value.StartsWith('\'') && (value.StartsWith("''") || "=+-@\t\r\n".Contains(value[1..].TrimStart(' ').FirstOrDefault()))) value = value[1..]; return value;
            }
            bool Has(string key) => raw.Keys.Any(x => Key(x) == Key(key));
            DateOnly? Date(string value, string field)
            {
                if (value.Length == 0 || value == "--") return null;
                if (DateOnly.TryParseExact(value, ["yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy", "dd/MM/yyyy", "d/M/yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) && date.Year >= 1900 && date <= today) return date;
                errors.Add($"{field}: use YYYY-MM-DD or a day-first date from 1900 through today."); return null;
            }
            decimal? Amount(string value)
            {
                if (value.Length == 0 || value == "--") return null;
                if (Regex.IsMatch(value, @"^\d+(\.\d{1,4})?$|^\d{1,3}(,\d{3})+(\.\d{1,4})?$") && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) && n <= 1000000000m) return n;
                errors.Add("Last bill amount must be 0–1,000,000,000 with at most four decimal places."); return null;
            }
            var name = Get("Client name", "Name"); var phone = Get("Contact number", "Contact", "Phone"); var email = Get("Email"); var source = Get("Source", "Source of client"); if (source.Length == 0) source = "Legacy import";
            try { var digits = Phone(phone); if (!canonical && input.PhoneRule == "TenDigits" && digits.Length != 10) errors.Add("Contact number must contain 10 digits for this legacy import rule."); } catch (OperationFailure e) { errors.Add(e.Message); }
            if (name.Length is < 1 or > 120) errors.Add("Client name is required and must be at most 120 characters.");
            try { Email(email); } catch (OperationFailure e) { errors.Add(e.Message); }
            var gender = Get("Gender"); if (gender.Length == 0) gender = "Unspecified"; gender = gender.ToUpperInvariant() switch { "MALE" => "Male", "FEMALE" => "Female", "OTHER" => "Other", "UNSPECIFIED" => "Unspecified", _ => gender };
            if (!new[] { "Male", "Female", "Other", "Unspecified" }.Contains(gender)) errors.Add("Gender must be Male, Female, Other or Unspecified.");
            var address = Get("Address"); var text = Get("Notes"); if (address.Length > 500 || email.Length > 256 || source.Length > 60 || text.Length > 2000) errors.Add("Email, address, source or notes exceed the supported length.");
            var first = Date(Get(canonical && Has("Imported first visit") ? "Imported first visit" : "First visit"), "First visit"); var last = Date(Get(canonical && Has("Imported last visit") ? "Imported last visit" : "Last visit"), "Last visit"); if (first is not null && last is not null && first > last) errors.Add("First visit must not be after last visit.");
            var lastServices = Get(canonical && Has("Imported last service") ? "Imported last service" : "Last service"); var lastProviders = Get(canonical && Has("Imported last provider") ? "Imported last provider" : "Last service provider"); if (lastServices.Length > 4000 || lastProviders.Length > 2000) errors.Add("Last-service/provider snapshot is too long.");
            var amount = Amount(Get(canonical && Has("Imported last bill amount") ? "Imported last bill amount" : "Last bill amount")); var pointsValue = Get("Points"); var points = 0; if (pointsValue.Length > 0 && (!int.TryParse(pointsValue, NumberStyles.None, CultureInfo.InvariantCulture, out points) || points is < 0 or > 1000000000)) errors.Add("Points must be a nonnegative whole number up to 1,000,000,000.");
            var sourceSystem = Get("Source system"); if (sourceSystem.Length == 0) sourceSystem = input.SourceSystem; if (!Regex.IsMatch(sourceSystem, "^[A-Za-z0-9_.-]{1,80}$")) errors.Add("Source system is invalid.");
            var sourceId = Get("Source ID", "Id"); if (sourceId.Length == 0) sourceId = $"file-{Hash(input.Content)}-{sequence}"; if (sourceId.Length > 200) errors.Add("Source ID must be at most 200 characters.");
            var code = Get("Client code"); if (code.Length == 0) code = "SRC-" + Hash(sourceSystem + "|" + sourceId); var invite = Get("Your Invite Code", "Invite code"); if (invite.Length == 0) invite = "IN-" + Hash(sourceSystem + "|" + sourceId); if (code.Length > 50 || invite.Length > 80) errors.Add("Client/invite code is too long.");
            var activeValue = Get("Active"); var active = true; if (activeValue.Length > 0 && !bool.TryParse(activeValue, out active)) errors.Add("Active must be true or false.");
            Guid? assigned = null; var assignedValue = Get("Assigned employee ID"); if (assignedValue.Length > 0) { if (Guid.TryParse(assignedValue, out var id)) assigned = id; else errors.Add("Assigned employee ID must be a valid ID."); }
            if (Get("Assigned to").Length > 0 && assigned is null) notes.Add("Assignment name is retained as metadata; no employee was inferred.");
            if (Get("Branch").Length > 0 && !string.Equals(Get("Branch"), branch, StringComparison.OrdinalIgnoreCase)) { if (!input.AllowBranchRemap) errors.Add("Confirm mapping this source branch to the selected branch."); else notes.Add("Source branch explicitly mapped to the selected branch."); }
            if (Get("Currency").Length > 0 && !string.Equals(Get("Currency"), currency, StringComparison.OrdinalIgnoreCase)) errors.Add("Source currency differs from this branch.");
            var metadata = Get("Source metadata"); if (metadata.Length == 0) metadata = JsonSerializer.Serialize(raw);
            else try { using var doc = JsonDocument.Parse(metadata, new JsonDocumentOptions { MaxDepth = 10 }); if (doc.RootElement.ValueKind != JsonValueKind.Object) errors.Add("Source metadata must be an object."); } catch (JsonException) { errors.Add("Invalid source metadata JSON."); }
            if (metadata.Length > 2000000 || raw.Any(x => x.Key.Length > 100 || x.Value.Length > (Key(x.Key) == "sourcemetadata" ? 2000000 : 4000))) errors.Add("A field or metadata value is too long.");
            var birth = Date(Get("Date of birth"), "Date of birth"); var anniversary = Date(Get("Anniversary"), "Anniversary");
            result.Add(new ClientImportRow(++sequence, new ClientInput(name, phone, email, address, gender, source, birth, anniversary, text, active, AssignedEmployeeId: assigned), code, invite, sourceSystem, sourceId, first, last, lastServices, lastProviders, amount, points, metadata, errors, notes));
        }
        return (result, warnings);
    }
}

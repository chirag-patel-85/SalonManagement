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

internal sealed record ConsumptionRow(int Row, string ProductName, Guid? ProductId, decimal PackSize, string Unit, decimal Quantity, string QuantityKind,
    string ProviderName, string ProviderCode, Guid? ProviderId, DateTime ConsumedAtUtc, string AssignedBy, string Remarks, bool Active,
    string SourceSystem, string SourceId, string Metadata, List<string> Errors, Guid? ProductVersion=null, Guid? ProviderVersion=null, decimal PackQuantity=0);
internal static class ConsumptionFiles
{
    public const string Schema="salon.consumption.v1";
    public static readonly string[] Headers=["Product","Quantity","Quantity mode","Pack size","Unit","Service provider","Provider code","Assigned by","Consumed at UTC","Remarks","Active","Source system","Source ID","Branch","Product ID","Provider ID","Source metadata","Schema version"];
    public static readonly string[] TemplateHeaders=["Product","Quantity","Quantity mode","Pack size","Unit","Service provider","Provider code","Assigned by","Date / Time","Remarks","Source ID"];
    static string Key(string s)=>new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    static string Hash(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
    internal static string Fingerprint(ConsumptionRow r)=>Hash(JsonSerializer.Serialize(new {r.ProductName,PackSize=r.PackSize.ToString("0.############",CultureInfo.InvariantCulture),r.Unit,Quantity=r.Quantity.ToString("0.############",CultureInfo.InvariantCulture),r.QuantityKind,r.ProviderName,r.ProviderCode,r.ConsumedAtUtc,r.AssignedBy,r.Remarks,r.Active}));
    internal static string Fingerprint(ProductConsumption r)=>Fingerprint(new ConsumptionRow(0,r.ProductName,r.ProductId,r.PackSize,r.Unit,r.Quantity,r.QuantityKind,r.ProviderName,r.ProviderCode,r.ProviderId,DateTime.SpecifyKind(r.ConsumedAtUtc,DateTimeKind.Utc),r.AssignedBy,r.Remarks,r.IsActive,r.SourceSystem,r.SourceRecordId??"","",[]));
    internal static List<ConsumptionRow> Parse(ConsumptionFileInput input,Branch branch) {
        Validate(input); Choice(input.DefaultQuantityKind,"Packs","Content"); Check(Regex.IsMatch(input.SourceSystem,"^[A-Za-z0-9_.-]{1,80}$"),"Use a source system of letters, digits, dot, dash or underscore."); var ext=Path.GetExtension(input.FileName).ToLowerInvariant(); List<Dictionary<string,string>> records;
        try {
            if(ext==".json") { Check(Encoding.UTF8.GetByteCount(input.Content)<=5000000,"Use a file no larger than 5 MB."); using var doc=JsonDocument.Parse(input.Content,new JsonDocumentOptions{MaxDepth=10}); Check(doc.RootElement.GetProperty("schema").GetString()==Schema,"Use a versioned consumption JSON export."); records=doc.RootElement.GetProperty("records").EnumerateArray().Select(x=>x.EnumerateObject().ToDictionary(p=>p.Name,p=>p.Value.GetString()??"")).ToList(); }
            else {
                List<string[]> table;
                if(ext==".xlsx")table=SpreadsheetTables.Read(Convert.FromBase64String(input.Content),input.SheetName??"",true,true);
                else { Check(ext is ".csv" or ".tsv","Use XLSX, CSV/TSV or versioned consumption JSON."); Check(Encoding.UTF8.GetByteCount(input.Content)<=5000000,"Use a file no larger than 5 MB."); using var parser=new TextFieldParser(new StringReader(input.Content.TrimStart('\uFEFF'))){HasFieldsEnclosedInQuotes=true,TrimWhiteSpace=false}; parser.SetDelimiters(ext==".tsv"?"\t":","); table=[]; while(!parser.EndOfData){table.Add(parser.ReadFields()!); Check(table.Count<=5001,"Import at most 5,000 consumption rows.");} }
                Check(table.Count>1 && table[0].Length is >=2 and <=30,"Include a header and consumption rows with 2–30 columns."); var headers=table[0].Select(x=>x.Trim()).ToArray(); Check(headers.Where(x=>x.Length>0).Select(Key).Distinct().Count()==headers.Count(x=>x.Length>0),"Use distinct column names.");
                records=table.Skip(1).Where(row=>row.Any(x=>!string.IsNullOrWhiteSpace(x))).Select(row=>{Check(row.Length<=headers.Length,"A row contains more values than headers."); Check(headers.Select((h,i)=>(h,i)).Where(x=>x.h.Length==0).All(x=>x.i>=row.Length || string.IsNullOrWhiteSpace(row[x.i])),"An unnamed column contains data."); return headers.Select((h,i)=>(h,v:i<row.Length?row[i]:"")).Where(x=>x.h.Length>0).ToDictionary(x=>x.h,x=>x.v);}).ToList();
            }
        }catch(OperationFailure){throw;}catch(Exception e)when(e is FormatException or JsonException or InvalidDataException or System.Xml.XmlException or ArgumentException or KeyNotFoundException or InvalidOperationException or MalformedLineException or DocumentFormat.OpenXml.Packaging.OpenXmlPackageException){throw new OperationFailure(400,"The consumption file could not be read. Use the sample or a supported export.");}
        Check(records.Count is >=1 and <=5000,"Import 1–5,000 consumption rows."); var rows=new List<ConsumptionRow>(); var zone=TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId);
        foreach(var(record,index)in records.Select((r,i)=>(r,i))) {
            Check(record.Count<=30 && record.Keys.All(x=>x.Length>0) && record.Keys.Select(Key).Distinct().Count()==record.Count,"Use distinct consumption headers."); var r=record.ToDictionary(x=>Key(x.Key),x=>x.Value.Trim()); string Get(params string[] keys)=>keys.Select(Key).Select(k=>r.GetValueOrDefault(k)).FirstOrDefault(v=>!string.IsNullOrEmpty(v))??""; var errors=new List<string>();
            if(ext==".csv" && Get("Schema version")==Schema)foreach(var k in r.Keys.ToArray())if(r[k].StartsWith('\''))r[k]=r[k][1..];
            decimal Number(string text,bool optional=false){if(optional && text.Length==0)return 0;if(!decimal.TryParse(text,NumberStyles.AllowDecimalPoint|NumberStyles.AllowThousands|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var n)){errors.Add("Quantity/pack size must be numeric.");return 0;}return n;}
            Guid? Id(string text){if(text.Length==0)return null;if(!Guid.TryParse(text,out var id)){errors.Add("Invalid local product/provider ID.");return null;}return id;}
            var at=Get("Consumed at UTC","Date / Time","Date time","Consumed at","Date"); DateTime utc=default;
            try { if(Regex.IsMatch(at,@"(Z|[+-]\d{2}:\d{2})$",RegexOptions.IgnoreCase) && DateTimeOffset.TryParse(at,CultureInfo.InvariantCulture,DateTimeStyles.None,out var offset))utc=offset.UtcDateTime;
                else { var formats=new[]{"yyyy-MM-ddTHH:mm:ss","yyyy-MM-ddTHH:mm","yyyy-MM-dd HH:mm:ss","yyyy-MM-dd","dd-MM-yyyy hh:mm:ss tt","dd-MM-yyyy HH:mm:ss","dd-MM-yyyy"}; Check(DateTime.TryParseExact(at,formats,CultureInfo.InvariantCulture,DateTimeStyles.AllowWhiteSpaces,out var local),"Use ISO date/time with offset, yyyy-MM-dd, or dd-MM-yyyy hh:mm:ss tt."); Check(!zone.IsInvalidTime(local) && !zone.IsAmbiguousTime(local),"The local time is ambiguous or invalid; include a UTC offset.");utc=TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local,DateTimeKind.Unspecified),zone); } ConsumptionEndpoints.Date(new DateTimeOffset(utc,TimeSpan.Zero)); }
            catch(OperationFailure e){errors.Add(e.Message);}catch(ArgumentException){errors.Add("Invalid consumption date/time.");}
            var mode=Get("Quantity mode","Quantity kind"); if(mode.Length==0)mode=input.DefaultQuantityKind; mode=mode.Equals("content",StringComparison.OrdinalIgnoreCase)?"Content":mode.Equals("packs",StringComparison.OrdinalIgnoreCase)?"Packs":mode;
            var quantity=Number(Get("Quantity")); var pack=Number(Get("Pack size","Volume"),true); var name=Get("Product","Product name"); var provider=Get("Service provider","Provider"); var code=Get("Provider code"); var assigned=Get("Assigned by"); var remarks=Get("Remarks","Remark"); var unit=Get("Unit"); var active=true;if(Get("Active").Length>0 && !bool.TryParse(Get("Active"),out active))errors.Add("Active must be true or false.");
            if(name.Length==0 || name.Length>300 || provider.Length>120 || code.Length>30 || assigned.Length>200 || remarks.Length>2000 || unit.Length>20)errors.Add("Check product/provider names and field lengths.");
            if(quantity<=0 || quantity>1000000000m || decimal.Round(quantity,12)!=quantity || pack<0 || pack>1000000000m || decimal.Round(pack,12)!=pack || mode is not("Packs" or "Content"))errors.Add("Use a positive quantity with at most 12 decimals and Packs or Content mode.");
            if(Get("Branch").Length>0 && Get("Branch")!=branch.Id.ToString() && !input.AllowBranchRemap)errors.Add("Source branch differs; explicitly map it to this branch.");
            var source=Get("Source system");if(source.Length==0)source=input.SourceSystem; var sourceId=Get("Source ID","Id"); var metadata=Get("Source metadata"); if(metadata.Length==0)metadata=JsonSerializer.Serialize(record);try{using var doc=JsonDocument.Parse(metadata,new JsonDocumentOptions{MaxDepth=10});if(doc.RootElement.ValueKind!=JsonValueKind.Object || metadata.Length>20000)errors.Add("Source metadata must be an object up to 20,000 characters.");}catch(JsonException){errors.Add("Invalid source metadata JSON.");}
            if(sourceId.Length==0)sourceId="row-"+Hash(JsonSerializer.Serialize(new{name,provider,code,utc}));if(sourceId.Length>200 || !Regex.IsMatch(source,"^[A-Za-z0-9_.-]{1,80}$"))errors.Add("Invalid source identifiers.");
            rows.Add(new ConsumptionRow(index+2,name,Id(Get("Product ID")),pack,unit,quantity,mode,provider,code,Id(Get("Provider ID")),utc,assigned,remarks,active,source,sourceId,metadata,errors));
        }
        var ids=new HashSet<string>();foreach(var r in rows)if(!ids.Add(r.SourceSystem+"|"+r.SourceId))r.Errors.Add("Duplicate source identity; use distinct source IDs for separate identical events.");return rows;
    }
}

using System.IO.Compression;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using static SalonManagement.Api.OperationsAccess;

namespace SalonManagement.Api;

// Application workbook I/O only: values are read without executing formulas or external links.
internal static class SpreadsheetTables
{
    public static List<string[]> Read(byte[] bytes, string sheetName, bool datesAsIso = false, bool preserveTime = false)
    {
        Check(bytes.Length <= 5_000_000, "Workbooks must be at most 5 MB.");
        using (var archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read))
        {
            Check(archive.Entries.Count <= 200 && archive.Entries.Sum(x => x.Length) <= 20_000_000, "This workbook exceeds the supported expanded size.");
            Check(!archive.Entries.Any(x => x.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)), "Use a workbook without macros.");
        }
        using var document = SpreadsheetDocument.Open(new MemoryStream(bytes), false, new OpenSettings { MaxCharactersInPart = 20_000_000 });
        var workbook = document.WorkbookPart ?? throw new OperationFailure(400, "The workbook has no workbook part.");
        var root = workbook.Workbook ?? throw new OperationFailure(400, "The workbook content is missing.");
        var sheets = root.Sheets?.Elements<Sheet>().ToList() ?? [];
        var sheet = !string.IsNullOrWhiteSpace(sheetName) ? sheets.FirstOrDefault(x => x.Name?.Value == sheetName)
            : sheets.Count == 1 ? sheets[0] : sheets.FirstOrDefault(x => string.Equals(x.Name?.Value, "Services", StringComparison.OrdinalIgnoreCase));
        Check(sheet is not null, "Choose the worksheet name when a workbook has multiple worksheets, or check the supplied worksheet name.");
        var part = workbook.GetPartById(sheet!.Id!.Value!) as WorksheetPart ?? throw new OperationFailure(400, "The selected worksheet cannot be read.");
        var shared = workbook.SharedStringTablePart?.SharedStringTable?.Elements<SharedStringItem>().Select(x => x.InnerText).ToArray() ?? [];
        var styles = workbook.WorkbookStylesPart?.Stylesheet;
        var formats = styles?.CellFormats?.Elements<CellFormat>().ToArray() ?? [];
        var custom = styles?.NumberingFormats?.Elements<NumberingFormat>().Where(x => x.NumberFormatId?.Value is not null).ToDictionary(x => x.NumberFormatId!.Value, x => x.FormatCode?.Value ?? "") ?? [];
        var date1904 = root.WorkbookProperties?.Date1904?.Value == true;
        var rows = new List<string[]>();
        var worksheet = part.Worksheet ?? throw new OperationFailure(400, "The worksheet content is missing.");
        foreach (var row in worksheet.GetFirstChild<SheetData>()?.Elements<Row>() ?? [])
        {
            var cells = new List<string>(); var position = 0;
            foreach (var cell in row.Elements<Cell>())
            {
                Check(cell.CellFormula is null, "The selected sheet contains formulas. Export or paste values before importing.");
                if (!string.IsNullOrEmpty(cell.CellReference?.Value))
                {
                    var column = 0;
                    foreach (var letter in cell.CellReference.Value.TakeWhile(char.IsLetter)) column = checked(column * 26 + char.ToUpperInvariant(letter) - 'A' + 1);
                    position = column - 1;
                }
                Check(position is >= 0 and < 40, "Use at most 40 worksheet columns.");
                while (cells.Count <= position) cells.Add("");
                var value = cell.DataType?.Value == CellValues.InlineString ? cell.InlineString?.InnerText ?? "" : cell.CellValue?.InnerText ?? "";
                if (cell.DataType?.Value == CellValues.SharedString)
                {
                    Check(int.TryParse(value, out var index) && index >= 0 && index < shared.Length, "The worksheet contains an invalid shared string reference."); value = shared[index];
                }
                Check(cell.DataType?.Value != CellValues.Error, "The worksheet contains an error cell. Correct it before importing.");
                if (datesAsIso && (cell.DataType is null || cell.DataType.Value == CellValues.Number) && cell.StyleIndex?.Value is { } style && style < formats.Length)
                {
                    var format = formats[style].NumberFormatId?.Value ?? 0;
                    var code = custom.GetValueOrDefault(format, "");
                    var tokens = System.Text.RegularExpressions.Regex.Replace(code, "\"[^\"]*\"|\\\\.|\\[[^\\]]*\\]", "");
                    var isDate = format is >= 14 and <= 22 || System.Text.RegularExpressions.Regex.IsMatch(tokens, "[dy]", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (isDate && double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var serial))
                    {
                        Check(date1904 || serial != 60, "Excel's fictitious 1900-02-29 date cannot be imported.");
                        value = (date1904 ? new DateTime(1904, 1, 1).AddDays(serial) : DateTime.FromOADate(serial < 60 ? serial + 1 : serial)).AddMilliseconds(preserveTime ? 500 : 0).ToString(preserveTime ? "yyyy-MM-ddTHH:mm:ss" : "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
                cells[position++] = value;
            }
            if (cells.Any(x => !string.IsNullOrWhiteSpace(x))) rows.Add(cells.ToArray());
            Check(rows.Count <= 5001, "Import at most 5,000 data rows per workbook.");
        }
        return rows;
    }

    public static byte[] Write(string[] headers, IEnumerable<string[]> rows, string sheetName = "Services", IReadOnlySet<string>? numericHeaders = null)
    {
        using var stream = new MemoryStream();
        using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
        {
            var workbook = document.AddWorkbookPart(); workbook.Workbook = new Workbook();
            var part = workbook.AddNewPart<WorksheetPart>();
            var data = new SheetData(); part.Worksheet = new Worksheet(data);
            var sheets = workbook.Workbook.AppendChild(new Sheets()); sheets.Append(new Sheet { Id = workbook.GetIdOfPart(part), SheetId = 1, Name = sheetName });
            foreach (var values in new[] { headers }.Concat(rows))
            {
                var row = new Row();
                for (var column = 0; column < values.Length; column++)
                {
                    var value = values[column];
                    var numeric = !ReferenceEquals(values, headers) && value.Length > 0 && (numericHeaders?.Contains(headers[column]) == true || headers[column] is "Price" or "Membership price" or "Reward point" or "Amount" or "Monthly salary" or "Service commission" or "Product commission" or "Last bill amount" or "Imported last bill amount" or "Points");
                    row.Append(numeric ? new Cell { DataType = CellValues.Number, CellValue = new CellValue(value) }
                        : new Cell { DataType = CellValues.InlineString, InlineString = new InlineString(new Text(value) { Space = SpaceProcessingModeValues.Preserve }) });
                }
                data.Append(row);
            }
            part.Worksheet.Save(); workbook.Workbook.Save();
        }
        return stream.ToArray();
    }
}

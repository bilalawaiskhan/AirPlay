using System.Text;
using ClosedXML.Excel;
using System.Xml.Linq;
namespace AirPlay;

public record ReportRow(string Venue, string Sport, string Status, int Count, int Minutes)
{
    public int VenueId { get; init; }
}
public static class Export
{
    public static byte[] Workbook(IEnumerable<object?[]> rows)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("AirPlay");
        int n = 0;
        foreach (var row in rows)
        {
            n++;
            for (int j = 0; j < row.Length; j++)
            {
                var cell = sheet.Cell(n, j + 1);
                switch (row[j])
                {
                    case int number: cell.Value = number; break;
                    case double percent: cell.Value = percent / 100; cell.Style.NumberFormat.Format = "0.00%"; break;
                    case string text: cell.Value = text; break;
                }
            }
        }
        var header = sheet.Range(1, 1, 1, 10);
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#19282B");
        sheet.Row(1).Height = 24;
        sheet.Columns(1, 4).Width = 28;
        sheet.Columns(5, 9).Width = 21;
        sheet.Column(10).Width = 55;
        sheet.Cell(2, 10).Style.Alignment.WrapText = true;
        sheet.Row(2).Height = 54;
        sheet.SheetView.FreezeRows(1);
        sheet.Range(1, 1, n, 10).SetAutoFilter();
        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }

    public static byte[] SpreadsheetXml(IEnumerable<object?[]> rows)
    {
        XNamespace ss = "urn:schemas-microsoft-com:office:spreadsheet";
        XElement Cell(object? v) => new(ss + "Cell", new XElement(ss + "Data",
            new XAttribute(ss + "Type", v is int or double ? "Number" : "String"), v));
        var table = new XElement(ss + "Table", rows.Select(row => new XElement(ss + "Row", row.Select(Cell))));
        var document = new XDocument(new XProcessingInstruction("mso-application", "progid=\"Excel.Sheet\""),
            new XElement(ss + "Workbook", new XAttribute(XNamespace.Xmlns + "ss", ss),
                new XElement(ss + "Worksheet", new XAttribute(ss + "Name", "AirPlay"), table)));
        using var stream = new MemoryStream();
        document.Save(stream);
        return stream.ToArray();
    }
}

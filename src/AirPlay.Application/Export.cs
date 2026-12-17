using System.Text;
using System.Security;
namespace AirPlay;

public record ReportRow(string Venue, string Sport, string Status, int Count, int Minutes)
{
    public int VenueId { get; init; }
}
public static class Export
{
    public static string Download(IEnumerable<ReportRow> rows, bool excel)
    {
        var data = rows.Select(r => new[] { r.Venue, r.Sport, r.Status, r.Count.ToString(), r.Minutes.ToString() }).Prepend(["Facility", "Sport", "Status", "Bookings", "Minutes"]);
        static string Quote(string value)
        {
            var s = value.TrimStart();
            if (s.Length > 0 && "=+-@".Contains(s[0])) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        string content = excel ? """
 <?xml version="1.0" encoding="utf-8"?>
 <?mso-application progid="Excel.Sheet"?>
 <Workbook xmlns="urn:schemas-microsoft-com:office:spreadsheet" xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet"><Worksheet ss:Name="Reservations"><Table>
 """ + string.Concat(data.Select(row => "<Row>" + string.Concat(row.Select(v => "<Cell><Data ss:Type=\"String\">" + SecurityElement.Escape(v) + "</Data></Cell>")) + "</Row>")) + "</Table></Worksheet></Workbook>" :
        string.Join("\r\n", data.Select(row => string.Join(",", row.Select(Quote))));
        return "data:" + (excel ? "application/xml" : "text/csv") + ";base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(content));
    }
}

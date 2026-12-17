using Xunit;
using AirPlay;
public class Security
{
    [Fact]
    public void RejectUploads()
    {
        Assert.Throws<Refused>(() => Pictures.Clean(new byte[80]));
        Assert.Throws<Refused>(() => Pictures.Clean(new byte[Pictures.Limit + 1]));
        Assert.Throws<Refused>(() => Pictures.Clean("<svg/>"u8.ToArray()));
    }
    [Fact]
    public void SafeExports()
    {
        var row = new ReportRow("=3+4", "A&B", "Completed", 1, 60);
        var rows = ReportTable.Rows("PKT", [row], [], [new(1, "Court", 60, 120, 60)]);
        Assert.Contains("'=3+4", System.Text.Encoding.UTF8.GetString(ReportTable.Csv(rows)));
        Assert.Contains("A&amp;B", System.Text.Encoding.UTF8.GetString(Export.SpreadsheetXml(rows)));
        using var book = new ClosedXML.Excel.XLWorkbook(new MemoryStream(Export.Workbook(rows)));
        var sheet = book.Worksheet("AirPlay");
        Assert.False(sheet.Cell("B3").HasFormula);
        Assert.Equal("=3+4", sheet.Cell("B3").GetString());
        Assert.Equal(60d, sheet.Cell("F3").GetDouble());
        Assert.Equal(0.5, sheet.Cell("I4").GetDouble());
    }
    [Fact]
    public void RestrictionsExpire()
    {
        var p = new Player { Until = DateTime.UtcNow.AddMinutes(1) };
        Assert.True(Rules.Suspended(p)); p.Until = DateTime.UtcNow.AddMinutes(-1); Assert.False(Rules.Suspended(p));
    }
}

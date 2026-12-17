using AirPlay;
using Xunit;

public class ReportTests
{
    [Fact]
    public void CsvPreservesUnicodeAndNeutralizesSpreadsheetInput()
    {
        var rows = ReportTable.Rows("PKT", [new ReportRow("  =1, \"ملتان\"", "Futsal", "Completed", 2, 90)],
            [new ReportRow("Participation", "@x", "Present", 1, 0)], [new(1, "Court", 90, 120, 60)]);
        var csv = System.Text.Encoding.UTF8.GetString(ReportTable.Csv(rows));
        Assert.StartsWith("\uFEFF", csv);
        Assert.Contains("\"'  =1, \"\"ملتان\"\"\"", csv);
        Assert.Contains("\"'@x\"", csv);
        Assert.Contains(",90,120,60,75,", csv);
        Assert.Contains("\"Present\",1,,,,,", csv);
    }

    [Fact]
    public void UsageClipsAndMergesClosures()
    {
        var venue = new Venue { Id = 1, Open = 8, Close = 12 };
        var date = new DateTime(2026, 12, 17);
        Closure Block(int start, int end) => new() { VenueId = 1, Start = Rules.Utc(date.AddHours(start)), End = Rules.Utc(date.AddHours(end)) };
        var usage = FacilityUsage.Calculate(venue, date, date, [Block(9,10), Block(7,10), Block(12,13)],
            [new ReportRow("Court","Sport","Confirmed",1,60) { VenueId = 1 },
             new ReportRow("Court","Sport","Cancelled",1,60) { VenueId = 1 }]);
        Assert.Equal(120, usage.Blocked);
        Assert.Equal(120, usage.Available);
        Assert.Equal(50d, usage.Percent);
        Assert.Null(FacilityUsage.Calculate(venue, date, date, [Block(7,13)], []).Percent);
    }
}

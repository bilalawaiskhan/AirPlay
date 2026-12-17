using AirPlay;
using static AirPlay.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.JSInterop;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Forms;
namespace AirPlay.Web;

public partial class Portal
{
    DateTime fromDate = Local(DateTime.UtcNow).Date.AddDays(-30), through = Local(DateTime.UtcNow).Date.AddDays(7);
    int reportVenue, reportSport;
    string reportStatus = "", department = "", matchState = "", interval = "Daily";
    ReportFilter applied = new(Local(DateTime.UtcNow).Date.AddDays(-30), Local(DateTime.UtcNow).Date.AddDays(7));
    ReportData? data;
    List<ReportRow> report => data?.Totals ?? [];
    List<ReportRow> trends => data?.Trends ?? [];
    List<FacilityUsage> usage => data?.Usage ?? [];
    string period => string.Join(" · ", new[] {
        $"{applied.From:dd MMM yyyy} – {applied.Through:dd MMM yyyy} PKT", applied.Interval,
        venues.Find(v => v.Id == applied.Venue)?.Name, sports.Find(s => s.Id == applied.Sport)?.Name,
        applied.Status, applied.Department, applied.Match }.Where(x => !string.IsNullOrEmpty(x)));
    Weights weights = new();
    ReportFilter DraftFilter() => new(fromDate, through, reportVenue, reportSport, reportStatus, department.Trim(), matchState, interval);
    async Task ApplyReport()
    {
        try
        {
            var filter = DraftFilter();
            filter.Validate();
            message = "";
            applied = filter;
            data = null;
            await Refresh();
        }
        catch (Refused e) { message = e.Message; }
    }
    Task ResetReport()
    {
        fromDate = Today.AddDays(-30); through = Today.AddDays(7);
        reportVenue = reportSport = 0;
        reportStatus = department = matchState = "";
        interval = "Daily";
        return ApplyReport();
    }
    async Task LoadReports(Store db)
    {
        if (!admin) { data = null; return; }
        if (weights.Id == 0) weights = await db.Weightss.SingleAsync();
        var snapshot = await ReportData.Read(db, me!, applied);
        if (snapshot.Filter == applied) data = snapshot;
    }
    async Task DownloadReport(string format)
    {
        var snapshot = data;
        if (snapshot == null || snapshot.Filter != applied) return;
        string scope = period;
        try
        {
            await using var db = await Factory.CreateDbContextAsync();
            await Actor(db);
            Require(admin);
            var rows = ReportTable.Rows(scope, snapshot.Totals, snapshot.Trends, snapshot.Usage);
            var (bytes, mime) = format switch
            {
                "csv" => (ReportTable.Csv(rows), "text/csv;charset=utf-8"),
                "xlsx" => (Export.Workbook(rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),
                "xml" => (Export.SpreadsheetXml(rows), "application/xml"),
                _ => throw new Refused("Choose an export format.")
            };
            using var stream = new DotNetStreamReference(new MemoryStream(bytes));
            await JS.InvokeVoidAsync("downloadReport", "AirPlay." + format, mime, stream);
        }
        catch (Refused e) { data = null; message = e.Message; }
        catch (Exception e) { Log.LogError(e, "Report export failed"); message = "Could not download the report."; }
    }

    Task SaveWeights() => Change("Weights", "Ranking", async (db, p) =>
    {
        var values = new[] { weights.Sport, weights.Availability, weights.Position, weights.Skill, weights.History, weights.Space };
        Require(values.All(x => x >= 0 && x <= 100) && values.Sum() > 0, "Choose weights between 0 and 100 with at least one positive value.");
        db.Entry(await db.Weightss.SingleAsync()).CurrentValues.SetValues(weights);
    }, true);


}

using System.Globalization;
using System.Text;
namespace AirPlay;

public static class ReportTable
{
    public static IEnumerable<object?[]> Rows(string scope, IEnumerable<ReportRow> bookings,
        IEnumerable<ReportRow> trends, IEnumerable<FacilityUsage> usage)
    {
        yield return ["Report", "Facility", "Sport or department", "Status or category", "Count", "Minutes",
            "Available minutes", "Closed minutes", "Utilization (%)", "Applied filters"];
        yield return ["Scope", null, null, null, null, null, null, null, null, scope];
        foreach (var r in bookings)
            yield return ["Bookings", r.Venue, r.Sport, r.Status, r.Count, r.Minutes, null, null, null, null];
        foreach (var r in usage)
            yield return ["Utilization", r.Name, null, "Reserved", null, r.Reserved, r.Available, r.Blocked,
                r.Percent is double percent ? Math.Round(percent, 2) : null, null];
        foreach (var r in trends)
            yield return [r.Venue, null, r.Sport, r.Status, r.Count,
                r.Venue is "Participation" or "Matches" or "Feedback (all venues)" || r.Venue.StartsWith("Joined seats") ? null : r.Minutes,
                null, null, null, null];
    }

    static string Field(object? value)
    {
        if (value is not string text) return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        var start = text.AsSpan().TrimStart();
        if (!start.IsEmpty && "=+-@".Contains(start[0])) text = "'" + text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }

    public static byte[] Csv(IEnumerable<object?[]> rows)
    {
        using var stream = new MemoryStream();
        using (var writer = new StreamWriter(stream, new UTF8Encoding(true), leaveOpen: true))
            foreach (var row in rows) writer.Write(string.Join(",", row.Select(Field)) + "\r\n");
        return stream.ToArray();
    }
}

using System.Globalization;
using System.Text.RegularExpressions;
using static AirPlay.Rules;

namespace AirPlay;

public static class Validation
{
    public static string CardNumber(string? value)
    {
        var canonical = CanonicalCard(value);
        Require(string.IsNullOrWhiteSpace(value) || canonical.Length is > 0 and <= 32,
            "Enter a university card number with up to 32 letters or digits.");
        return canonical;
    }

    public static string CanonicalCard(string? value) =>
        new((value ?? "").Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    public static void Text(string? value, string field, int limit, bool optional = false)
    {
        Require(optional || !string.IsNullOrWhiteSpace(value), $"Enter {field}.");
        Require(value == null || value.Length <= limit && !value.Any(c => char.IsControl(c) && c is not ('\n' or '\r' or '\t')),
            $"Use at most {limit} characters for {field} and remove control characters.");
    }

    public static bool Image(string url) => url == "" || Regex.IsMatch(url, @"\A/pictures/[a-f0-9]{32}\.png\z")
        || url.Length <= 2048 && !url.Any(char.IsWhiteSpace) && Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == "https" && uri.UserInfo == "" && uri.Host != "";

    static string[] Tokens(string csv) => csv.Split(',', StringSplitOptions.TrimEntries);

    static string Choices(string csv, IEnumerable<string> options, string field)
    {
        if (string.IsNullOrWhiteSpace(csv)) return "";
        var allowed = options.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var values = Tokens(csv);
        Require(values.All(x => x.Length > 0 && allowed.Contains(x)), $"Choose valid {field} from the displayed options.");
        return string.Join(", ", values.Distinct(StringComparer.OrdinalIgnoreCase));
    }

    public static void Profile(Player p, IReadOnlyCollection<Sport> sports)
    {
        Text(p.Name, "your name", 120);
        Text(p.Department, "your department", 120);
        Text(p.Degree, "your degree", 120);
        Text(p.Bio, "bio", 500, true);
        p.Registration = CardNumber(p.Registration);
        Require(p.Semester is >= 1 and <= 16, "Choose a semester from 1 to 16.");
        Require(p.Skill is >= 1 and <= 3, "Choose a skill level from 1 to 3.");
        Require(Image(p.Photo), "Use an HTTPS picture URL or upload a PNG.");
        p.Days = Choices(p.Days, ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"], "days (Mon to Sun)");
        if (!string.IsNullOrWhiteSpace(p.Times))
        {
            var hours = Tokens(p.Times).Select(x => int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out int h) ? h : -1).ToArray();
            Require(hours.All(x => x is >= 0 and <= 23), "Enter whole hours from 0 to 23 separated by commas.");
            p.Times = string.Join(", ", hours.Distinct());
        }
        else p.Times = "";
        p.Sports = Choices(p.Sports, sports.Select(s => s.Name), "sports");
        p.Positions = Choices(p.Positions, sports.Where(s => p.Sports == "" || Recommendations.Common(p.Sports, s.Name))
            .SelectMany(s => Tokens(s.Positions)), "positions");
        p.Name = p.Name.Trim(); p.Degree = p.Degree.Trim(); p.Department = p.Department.Trim();
    }

    public static void SportSettings(Sport s)
    {
        Text(s.Name, "a sport name", 100);
        s.Name = s.Name.Trim();
        Require(!s.Name.Contains(',') && s.Minimum > 0 && s.Maximum >= s.Minimum && s.PerSide > 0 && s.Sides > 1
            && (long)s.PerSide * s.Sides == s.Maximum && s.Minutes is > 0 and <= 1440 && s.Subs >= 0
            && (long)s.Maximum + s.Subs <= int.MaxValue, "Check sport name, duration and capacities. Maximum must equal players per side times sides.");
        if (s.Positions != "") s.Positions = Choices(s.Positions, Tokens(s.Positions), "positions");
    }

    public static void Facility(Venue v)
    {
        Text(v.Name, "a facility name", 120);
        v.Name = v.Name.Trim();
        Require(v.Status is "Available" or "Temporarily unavailable" or "Under maintenance" or "Closed" or "Inactive", "Choose a listed facility status.");
        Require(Image(v.Image) && v.Open >= 0 && v.Close <= 24 && v.Open < v.Close && v.Minutes >= 10
            && v.Minutes <= (v.Close - v.Open) * 60 && v.Capacity > 0 && v.Window is > 0 and <= 365
            && v.Daily > 0 && v.Limit > 0 && v.Notice >= 0 && v.Notice < v.Window * 1440 && v.Deadline >= 0,
            "Check facility hours, capacity, image and limits. Notice must be shorter than the advance window.");
    }

    public static void Match(Game g, Booking b)
    {
        Text(g.Title, "a match title", 120);
        Text(g.Description, "match description", 2000, true);
        Require(g.Kind is "Friendly" or "Competitive" or "Practice" or "Casual", "Choose a listed match type.");
        Require(g.Skill is >= 1 and <= 3 && g.Required >= b.Sport.Minimum && g.Required <= g.Capacity &&
            g.Capacity <= b.Sport.Maximum && g.Subs >= 0 && g.Subs <= b.Sport.Subs &&
            (long)g.Capacity + g.Subs <= b.Venue.Capacity && g.Policy is "Open" or "Approval" or "Invite",
            "Check skill, joining policy and capacity against sport and venue limits.");
        g.Positions = Choices(g.Positions, Tokens(b.Sport.Positions), "positions");
    }

    public static void TeamSettings(Team t)
    {
        Text(t.Name, "a team name", 120);
        Text(t.Description, "team description", 2000, true);
        Require(Image(t.Logo) && t.MemberLimit is >= 2 and <= 100 && t.Skill is >= 1 and <= 3, "Check logo, membership limit (2–100) and skill (1–3).");
    }

    public static void Score(string result) =>
        Require(Regex.IsMatch(result, @"\A[0-9]+\s*[-:–]\s*[0-9]+\z"), "Enter two nonnegative scores, for example 3-2.");
}

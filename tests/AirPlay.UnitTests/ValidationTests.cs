using AirPlay;
using Xunit;

public class ValidationTests
{
    [Theory]
    [InlineData(" au-123 45 ", "AU12345")]
    [InlineData("12.345/AB", "12345AB")]
    [InlineData("", "")]
    public void UniversityCardNumbersHaveOneCanonicalForm(string value, string expected) =>
        Assert.Equal(expected, Validation.CardNumber(value));

    [Fact]
    public void UniversityCardNumberRejectsPunctuationOnlyAndExcessiveLength()
    {
        Assert.Throws<Refused>(() => Validation.CardNumber("---"));
        Assert.Throws<Refused>(() => Validation.CardNumber(new string('A', 33)));
    }

    static Sport Futsal => new() { Name = "Futsal", Positions = "Goalkeeper, Winger, Pivot" };
    static Player Student => new() { Name = "Ayesha", Degree = "BS", Department = "CS", Semester = 1 };

    [Theory]
    [InlineData("Name", "  ")]
    [InlineData("Department", "")]
    [InlineData("Degree", " ")]
    [InlineData("Semester", "0")]
    [InlineData("Semester", "17")]
    [InlineData("Skill", "0")]
    [InlineData("Skill", "4")]
    [InlineData("Days", "Mon, Holiday")]
    [InlineData("Times", "-1")]
    [InlineData("Times", "14, 24")]
    [InlineData("Times", "16.5")]
    [InlineData("Sports", "Unknown")]
    [InlineData("Positions", "Unknown")]
    [InlineData("Photo", "http://example.org/a.png")]
    [InlineData("Photo", "https://user@example.org/a")]
    [InlineData("Photo", "javascript:alert(1)")]
    [InlineData("Photo", "/pictures/../file.png")]
    public void InvalidProfile(string field, string value)
    {
        var p = Student;
        var property = typeof(Player).GetProperty(field)!;
        property.SetValue(p, Convert.ChangeType(value, property.PropertyType));
        Assert.Throws<Refused>(() => Validation.Profile(p, [Futsal]));
    }

    [Fact]
    public void ValidProfileNormalizesPreferences()
    {
        var p = Student;
        p.Days = "Mon, tue, MON"; p.Times = "09,0,23,9";
        p.Sports = "futsal"; p.Positions = "Goalkeeper, Winger"; p.Semester = 16; p.Skill = 3;
        p.Photo = "https://example.org/profile.png";
        Validation.Profile(p, [Futsal]);
        Assert.Equal("9, 0, 23", p.Times);
        Assert.Equal("Mon, tue", p.Days);
    }

    [Theory]
    [InlineData("Open", -1)]
    [InlineData("Close", 25)]
    [InlineData("Open", 20)]
    [InlineData("Minutes", 0)]
    [InlineData("Minutes", 721)]
    [InlineData("Capacity", 0)]
    [InlineData("Window", 0)]
    [InlineData("Window", 366)]
    [InlineData("Notice", -1)]
    [InlineData("Notice", 10080)]
    [InlineData("Daily", 0)]
    [InlineData("Limit", 0)]
    [InlineData("Deadline", -1)]
    public void FacilityPolicy(string field, int number)
    {
        var v = new Venue { Name = "Court" };
        Validation.Facility(v);
        typeof(Venue).GetProperty(field)!.SetValue(v, number);
        Assert.Throws<Refused>(() => Validation.Facility(v));
    }

    [Theory]
    [InlineData(0, 10, 0, 2)]
    [InlineData(7, 6, 0, 2)]
    [InlineData(10, 11, 0, 2)]
    [InlineData(10, 10, 1, 2)]
    [InlineData(10, 10, -1, 2)]
    [InlineData(2, 10, 0, 4)]
    public void MatchLimits(int required, int capacity, int subs, int skill)
    {
        var b = new Booking { Sport = Futsal, Venue = new() };
        Assert.Throws<Refused>(() => Validation.Match(new() { Title = "Game", Required = required, Capacity = capacity, Subs = subs, Skill = skill }, b));
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(101, 2)]
    [InlineData(10, 0)]
    [InlineData(10, 4)]
    public void TeamLimits(int limit, int skill) =>
        Assert.Throws<Refused>(() => Validation.TeamSettings(new Team { Name = "Team", MemberLimit = limit, Skill = skill }));

    [Theory]
    [InlineData("3-2", true)]
    [InlineData("0 : 0", true)]
    [InlineData("-1-2", false)]
    [InlineData("1.5-2", false)]
    [InlineData("3", false)]
    [InlineData("", false)]
    public void Scores(string score, bool valid)
    {
        if (valid) Validation.Score(score); else Assert.Throws<Refused>(() => Validation.Score(score));
    }

    [Fact]
    public void RejectInvalidSportSettings()
    {
        var sport = Futsal;
        Validation.SportSettings(sport);
        sport.Maximum = 11;
        Assert.Throws<Refused>(() => Validation.SportSettings(sport));
        sport.Maximum = 10; sport.Subs = -1;
        Assert.Throws<Refused>(() => Validation.SportSettings(sport));
    }

}

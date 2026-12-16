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
        string Content(bool xml) => System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(Export.Download([row], xml).Split(',')[1]));
        Assert.Contains("'=3+4", Content(false));
        Assert.Contains("A&amp;B", Content(true));
    }
    [Fact]
    public void RestrictionsExpire()
    {
        var p = new Player { Until = DateTime.UtcNow.AddMinutes(1) };
        Assert.True(Rules.Suspended(p)); p.Until = DateTime.UtcNow.AddMinutes(-1); Assert.False(Rules.Suspended(p));
    }
}

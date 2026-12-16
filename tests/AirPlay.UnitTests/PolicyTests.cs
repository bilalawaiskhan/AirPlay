using Xunit;
using AirPlay;
public class PolicyTests
{
    [Theory]
    [InlineData("000000@students.au.edu.pk", true, null, true)]
    [InlineData("000000@students.au.edu.pk", false, null, false)]
    [InlineData("a@gmail.com", true, null, false)]
    [InlineData("a@students.au.edu.pk.fake", true, null, false)]
    [InlineData("a@students.au.edu.pk", true, "au.edu.pk", false)]
    [InlineData("a.b@STUDENTS.AU.EDU.PK", true, "students.au.edu.pk", true)]
    [InlineData("student@au.edu.pk", true, null, false)]
    [InlineData("student@sub.students.au.edu.pk", true, null, false)]
    [InlineData("student@students.au.edu.pk.", true, null, false)]
    [InlineData("student@students.au.edu.pk ", true, null, false)]
    [InlineData("student@students.au.edu.pk\n", true, null, false)]
    [InlineData("student@gmail.com@students.au.edu.pk", true, null, false)]
    [InlineData("student@students.au.edu.pK", true, null, false)]
    [InlineData("student@students.au.edu.pk", true, "", false)]
    [InlineData("@students.au.edu.pk", true, null, false)]
    [InlineData(".a@students.au.edu.pk", true, null, false)]
    [InlineData("a..b@students.au.edu.pk", true, null, false)]
    [InlineData("", true, null, false)]
    [InlineData(null, true, null, false)]
    public void Domain(string? email, bool verified, string? hd, bool expected) => Assert.Equal(expected, Rules.Allowed(email, verified, hd));
    [Fact] public void Adjacent() { var now = DateTime.UtcNow; Assert.False(Rules.Overlap(now, now.AddHours(1), now.AddHours(1), now.AddHours(2))); }
}

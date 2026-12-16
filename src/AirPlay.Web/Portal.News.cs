using AirPlay;
using static AirPlay.Rules;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Forms;
namespace AirPlay.Web;

public partial class Portal
{
    List<Bulletin> bulletins = [];
    Bulletin news = new() { Start = Local(DateTime.UtcNow), End = Local(DateTime.UtcNow.AddDays(7)) };
    Task Announce() => Change("Announce", news.Title, (db, p) =>
    {
        Validation.Text(news.Title, "a title", 160);
        Validation.Text(news.Body, "an announcement", 4000);
        Require(news.Audience is "Everyone" or "Students" or "Administrators", "Choose a valid audience.");
        Require(news.Start < news.End && Utc(news.End) > Now, "Enter a title, message and valid time range.");
        db.Bulletins.Add(new() { Title = news.Title, Body = news.Body, Kind = news.Kind, Audience = news.Audience, Start = Utc(news.Start), End = Utc(news.End) }); return Task.CompletedTask;
    }, true);
    Task Withdraw(int key) => Change("Withdraw", key.ToString(), async (db, p) => (await db.Bulletins.SingleAsync(a => a.Id == key)).End = Now, true);


}

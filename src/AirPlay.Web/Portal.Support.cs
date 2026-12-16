using AirPlay;
using static AirPlay.Rules;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Forms;
namespace AirPlay.Web;

public partial class Portal
{
    string result = "", description = "", subject = "", category = "Feedback";
    sealed class AccountForm
    {
        public string Reason { get; set; } = "";
        public string Registration { get; set; } = "";
        public DateTime Until { get; set; } = Local(DateTime.UtcNow.AddDays(1));
    }
    readonly Dictionary<string, AccountForm> accounts = [];
    readonly Dictionary<int, string> replies = [];
    AccountForm ForAccount(string key) => accounts.TryGetValue(key, out var form) ? form : accounts[key] = new();
    List<Ticket> tickets = [];
    List<Audit> audits = [];
    async Task LoadExtras(Store db)
    {
        tickets = await db.Tickets.Where(t => admin || t.AuthorId == id).OrderByDescending(t => t.Id).Take(100).ToListAsync();
        audits = admin ? await db.Audits.Include(a => a.Actor).OrderByDescending(a => a.Id).Take(200).ToListAsync() : [];
        await LoadReports(db);
    }
    async Task Account(string key, string action)
    {
        var form = ForAccount(key);
        string reason = form.Reason, registration = form.Registration;
        var until = form.Until;
        await Change(action, key, async (db, p) =>
    {
        Require(key != id, "Cannot modify your own account here.");
        var user = await db.Users.SingleAsync(x => x.Id == key);
        if (action == "Correct")
        {
            var number = registration.Trim();
            Require(number.Length is > 0 and <= 32 && number.All(char.IsAsciiDigit), "Enter a numeric registration number.");
            Require(!await db.Users.AnyAsync(x => x.Id != key && x.Registration == number), "Registration number already used.");
            user.Registration = number; return;
        }
        Require(action is "Reactivate" or "Suspend");
        Require(action == "Reactivate" ? user.Suspended() : !user.Suspended(), "Choose a valid account status change.");
        Require(reason.Trim() != "" && (action == "Reactivate" || Utc(until) > Now), "Provide a reason and valid end date.");
        user.Until = action == "Reactivate" ? null : Utc(until); user.Restriction = reason; user.SecurityStamp = Guid.NewGuid().ToString();
    }, true, reason);
        if (message.StartsWith("Saved")) accounts.Remove(key);
    }
    Task Submit() => Change("Support", category, (db, p) =>
    {
        Require(category is "Feedback" or "Complaint" or "Facility issue" or "Player report", "Choose a support category.");
        Validation.Text(subject, "a subject", 160);
        Validation.Text(description, "details", 4000);
        db.Tickets.Add(new() { Author = p, Kind = category, Body = description, Subject = subject }); return Task.CompletedTask;
    });
    Task Review(int key, string state) => Change("Review " + state, key.ToString(), async (db, p) =>
    {
        Require(state is "In review" or "Resolved" or "Dismissed");
        var reply = replies.GetValueOrDefault(key, "");
        Validation.Text(reply, "a reply", 4000);
        var t = await db.Tickets.SingleAsync(t => t.Id == key); t.Response = reply; t.Status = state; t.Updated = Now;
        db.Notify(t.AuthorId, $"Support #{key} · {state}");
    }, true);
    Task Attend(int key, string status) => Change("Attendance", key.ToString(), async (db, p) =>
    {
        var r = await db.Seats.Include(x => x.Game!).ThenInclude(g => g.Booking).SingleAsync(s => s.Id == key);
        Require(r.Status == "Joined" && r.Game != null && !r.Game.Cancelled && r.Game.Booking.OwnerId == id && r.Game.Booking.End <= Now);
        Require(status is "Present" or "Absent");
        r.Attendance = status; db.Notify(r.PlayerId, "Attendance recorded · " + status);
    });
    Task Result(int key) => Change("Result", key.ToString(), async (db, p) =>
    {
        var g = await db.Games.Include(x => x.Booking).SingleAsync(x => x.Id == key);
        Require(!g.Cancelled && g.Booking.OwnerId == id && g.Booking.End <= Now);
        Validation.Score(result.Trim());
        g.Result = result;
    });


}

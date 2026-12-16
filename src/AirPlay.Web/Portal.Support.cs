using AirPlay;
using static AirPlay.Rules;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Forms;
namespace AirPlay.Web;

public partial class Portal
{
    string description = "", subject = "", category = "Feedback";
    sealed class ScoreForm { public string Score = "", Notes = ""; }
    readonly Dictionary<int, ScoreForm> scores = [];
    ScoreForm ScoreFor(Game g) => scores.TryGetValue(g.Id, out var form) ? form :
        scores[g.Id] = new() { Score = g.Result, Notes = g.ResultNotes ?? "" };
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
    string directoryDepartment = "", directoryStatus = "", historyUser = "";
    int directoryPage, historyPage;
    List<Player>? directory;
    List<StudentDirectory.Entry> history = [];
    async Task SearchAccounts(int pageNumber)
    {
        directoryPage = pageNumber;
        historyUser = "";
        await Refresh();
    }
    async Task ShowHistory(string user, int pageNumber)
    {
        historyUser = user;
        historyPage = pageNumber;
        history = [];
        await Refresh();
    }
    AdminOverview? overview;
    StudentStats? stats;
    async Task LoadExtras(Store db)
    {
        stats = admin ? null : await StudentStats.Read(db, me!);
        overview = admin ? await AdminOverview.Read(db, me!) : null;
        if (admin && page == "Players")
        {
            directory = await StudentDirectory.Search(db, me!, query.Trim(), directoryDepartment.Trim(), directoryStatus, directoryPage);
            if (historyUser != "") history = await StudentDirectory.History(db, me!, historyUser, historyPage);
        }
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
        if (action is "Pause bookings" or "Restore bookings")
        {
            await BookingRestrictions.Set(db, p, user, action == "Pause bookings" ? Utc(until) : null, reason);
            return;
        }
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
    }, true, action is "Suspend" or "Pause bookings" ? $"{reason} · Until {until:yyyy-MM-dd HH:mm} PKT" : reason);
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
    Task Attend(int key, string status) => Change("Attendance", key.ToString(),
        (db, p) => PostMatch.Mark(db, p, key, status), detail: status);
    async Task Result(int key)
    {
        var form = scores[key];
        await Change("Result", key.ToString(), (db, p) => PostMatch.Record(db, p, key, form.Score, form.Notes));
        if (message.StartsWith("Saved")) scores.Remove(key);
    }


}

using AirPlay;
using static AirPlay.Rules;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Forms;
namespace AirPlay.Web;

public partial class Portal
{
    Player? me;
    Player draft = new();
    string id = "", page = "Dashboard", message = "", stamp = "";
    bool admin, busy;
    DateTime Now => DateTime.UtcNow;
    DateTime Today => Local(Now).Date;
    string When(DateTime utc) => Local(utc).ToString("ddd dd MMM, HH:mm");
    string[] Tabs => ["Dashboard", "Facilities", "Bookings", "Matches", "Teams", "Players", "Inbox", "Recommendations", "Announcements", "Support", .. (admin ? new[] { "Sports", "Reports", "Audit" } : Array.Empty<string>()), "Profile"];
    List<Venue> venues = [];
    List<Sport> sports = [];
    List<Booking> books = [];
    List<Notice> notices = [];
    CancellationTokenSource stop = new();
    protected override async Task OnInitializedAsync()
    {
        var principal = (await Auth.GetAuthenticationStateAsync()).User;
        id = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        stamp = principal.FindFirstValue("AspNet.Identity.SecurityStamp") ?? "";
        if (long.TryParse(principal.FindFirstValue("airplay-expiry"), out var ticks)) expires = new DateTime(ticks, DateTimeKind.Utc);
        await Refresh();
        Updates.Changed += OnChanged; _ = Poll(stop.Token);
    }
    async Task Poll(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(12));
        try { while (await timer.WaitForNextTickAsync(token)) await InvokeAsync(async () => { if (!busy) { await Refresh(); StateHasChanged(); } }); } catch (OperationCanceledException) { }
    }
    void OnChanged() { _ = InvokeAsync(async () => { if (!busy && !stop.IsCancellationRequested) { await Refresh(); StateHasChanged(); } }); }
    public void Dispose() { Updates.Changed -= OnChanged; stop.Cancel(); stop.Dispose(); }
    async Task<Player> Actor(Store db)
    {
        var user = await db.Users.SingleAsync(p => p.Id == id);
        Require(Rules.Allowed(user.Email, user.EmailConfirmed) && !user.Suspended() && user.SecurityStamp == stamp && expires > Now, "Session ended or restricted. Sign in again.");
        admin = await (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ur.UserId == id && r.Name == "Administrator" select ur).AnyAsync();
        return user;
    }
    DateTime expires = DateTime.UtcNow.AddHours(4);
    bool refreshing;
    bool pendingRefresh;
    async Task Refresh()
    {
        if (refreshing) { pendingRefresh = true; return; }
        refreshing = true;
        try
        {
            await using var db = await Factory.CreateDbContextAsync();
            db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
            var first = me == null;
            me = await Actor(db);
            if (first) draft = await db.Users.SingleAsync(x => x.Id == id);
            if (!admin && me.Department == "") page = "Profile";
            sports = await db.Sports.OrderBy(s => s.Name).ToListAsync();
            venues = await db.Venues.Include(x => x.Sport).OrderBy(v => v.Name).ToListAsync();
            books = await db.Bookings.Include(b => b.Venue).Include(b => b.Owner).Where(b => admin || b.OwnerId == id).OrderByDescending(b => b.Start).Take(500).ToListAsync();
            notices = await db.Notices.Where(x => x.PlayerId == id).OrderByDescending(x => x.Id).Take(80).ToListAsync();
            var midnight = Utc(Today);
            schedule = await db.Bookings.Where(b => b.End > midnight && (b.Status == "Pending" || b.Status == "Confirmed")).Select(b => new Booking { Start = b.Start, End = b.End, VenueId = b.VenueId, OwnerId = b.OwnerId, Status = b.Status }).ToListAsync();
            blocks = await db.Closures.Where(c => c.End > Now).ToListAsync();
            await LoadMore(db);
        }
        catch (Refused e) { me = null; message = e.Message; }
        catch (Exception e) { Log.LogError(e, "Portal read failed"); message = "Cannot load records. Retrying…"; }
        finally { refreshing = false; }
        if (pendingRefresh) { pendingRefresh = false; await Refresh(); }
    }
    void SelectCourt(int key) { focusTarget = "calendar"; chosen = key; closureReason = ""; slot = default; }
    void Go(string tab) { focusTarget = "top"; closureReason = ""; query = ""; page = !admin && me?.Department == "" ? "Profile" : tab; message = ""; }
    async Task Change(string action, string target, Func<Store, Player, Task> work, bool restricted = false, string detail = "")
    {
        if (busy) return;
        busy = true;
        try
        {
            await using var db = await Factory.CreateDbContextAsync();
            await using var tx = await db.Gate();
            var actor = await Actor(db);
            Require(!restricted || admin);
            Require(admin || actor.Department != "" || action == "Profile", "Complete your profile first.");
            await work(db, actor);
            if (admin) db.Audits.Add(new Audit { ActorId = id, Target = target, Action = action, Detail = detail });
            await db.SaveChangesAsync(); await tx.CommitAsync(); if (action == "Closure") closureReason = "";
            Updates.Signal(); message = "Saved successfully.";
        }
        catch (Refused e) { message = e.Message; }
        catch (Exception e) { Log.LogError(e, "Write failed for {Action}", action); message = "Could not save. Check the details and retry."; }
        await Refresh(); busy = false;
    }
    Task SaveProfile() => Change("Profile", id, (db, p) =>
    {
        Validation.Profile(draft, sports);
        p.Name = draft.Name;
        p.Department = draft.Department;
        p.Degree = draft.Degree;
        p.Semester = draft.Semester;
        p.Photo = draft.Photo;
        p.Bio = draft.Bio;
        p.Sports = draft.Sports;
        p.Positions = draft.Positions;
        p.Days = draft.Days;
        p.Times = draft.Times;
        p.Skill = draft.Skill;
        p.Visible = draft.Visible;
        p.Alerts = draft.Alerts; p.EmailAlerts = draft.EmailAlerts;
        p.Department = p.Department.Trim(); return Task.CompletedTask;
    });


}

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
    bool admin, manager, busy;
    bool staff => admin || manager;
    DateTime Now => DateTime.UtcNow;
    DateTime Today => Local(Now).Date;
    string When(DateTime utc) => Local(utc).ToString("ddd dd MMM, HH:mm");
    string[] Tabs => admin ? ["Dashboard", "Facilities", "Bookings", "Players", "Equipment", "Sports", "Reports", "Audit", "Profile"] :
        manager ? ["Dashboard", "Facilities", "Bookings", "Equipment", "Profile"] :
        ["Dashboard", "Facilities", "Bookings", "Equipment", "Matches", "Teams", "Inbox", "Recommendations", "Support", "Profile"];
    List<Venue> venues = [];
    List<Sport> sports = [];
    List<Booking> books = [];
    List<BookingCard> cards = [];
    List<BasketballIssue> equipment = [];
    int basketballTotal;
    HashSet<string> managerIds = [];
    List<Notice> notices = [];
    CancellationTokenSource stop = new();
    protected override async Task OnInitializedAsync()
    {
        var principal = (await Auth.GetAuthenticationStateAsync()).User;
        id = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        stamp = principal.FindFirstValue("AspNet.Identity.SecurityStamp") ?? "";
        long.TryParse(principal.FindFirstValue("airplay-expiry"), out expires);
        admin = principal.IsInRole("ADMIN");
        manager = principal.IsInRole("SPORTS_COURT_MANAGER");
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
    Task<Player> Actor(Store db) => SessionAccess.Verify(db, id, stamp, expires, admin ? "ADMIN" : manager ? "SPORTS_COURT_MANAGER" : "STUDENT");
    long expires;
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
            if (!staff && me.Department == "") page = "Profile";
            sports = await db.Sports.OrderBy(s => s.Name).ToListAsync();
            venues = await db.Venues.Include(x => x.Sport).OrderBy(v => v.Name).ToListAsync();
            books = await db.Bookings.Include(b => b.Venue).ThenInclude(v => v.Sport).Include(b => b.Owner).Where(b => staff || b.OwnerId == id).OrderByDescending(b => b.Start).Take(500).ToListAsync();
            cards = await db.BookingCards.Include(c => c.Booking).ThenInclude(b => b.Sport).Include(c => c.Student)
                .Where(c => (staff || c.Booking.OwnerId == id) && c.Booking.Status == "Pending").OrderBy(c => c.BookingId).ToListAsync();
            equipment = await db.BasketballIssues.Include(i => i.Student).Where(i => staff || i.StudentId == id).OrderByDescending(i => i.Id).Take(250).ToListAsync();
            basketballTotal = await db.BasketballInventory.Where(i => i.Item == "Basketball").Select(i => i.Total).FirstOrDefaultAsync();
            managerIds = (from m in db.UserRoles join r in db.Roles on m.RoleId equals r.Id where r.Name == "SPORTS_COURT_MANAGER" select m.UserId).ToHashSet();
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
    void Go(string tab) { if (!Tabs.Contains(tab)) return; focusTarget = "top"; closureReason = ""; query = ""; page = !staff && me?.Department == "" ? "Profile" : tab; message = ""; }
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
            Require(staff || actor.Department != "" || action == "Profile", "Complete your profile first.");
            await work(db, actor);
            if (action is "Confirmed" or "Rejected") await UniversityWorkflows.RequireRole(db, actor, "SPORTS_COURT_MANAGER");
            if (action == "Profile" && !string.IsNullOrWhiteSpace(actor.Registration))
                Require(!await db.Users.AnyAsync(u => u.Id != actor.Id && u.Registration == actor.Registration), "That university card number belongs to another account.");
            if (admin) await AuditTrail.Save(db, actor, action, detail);
            else await db.SaveChangesAsync();
            await tx.CommitAsync(); if (action == "Closure") closureReason = "";
            Updates.Signal(); message = "Saved successfully.";
        }
        catch (Refused e) { message = e.Message; }
        catch (Exception e) { Log.LogError(e, "Write failed for {Action}", action); message = "Could not save. Check the details and retry."; }
        await Refresh(); busy = false;
    }
    Task SaveProfile() => Change("Profile", id, async (db, p) =>
    {
        Validation.Profile(draft, sports);
        if (draft.Registration != Validation.CanonicalCard(p.Registration)) await UniversityWorkflows.UpdateStudentCard(db, p, draft.Registration);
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
        p.Department = p.Department.Trim();
    });


}

using AirPlay;
using static AirPlay.Rules;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Forms;
namespace AirPlay.Web;

public partial class Portal
{
    Sport sport = new();
    Venue venue = new() { SportId = 1 };
    int chosen;
    string query = "";
    bool Fits(string text) => text.Contains(query, StringComparison.OrdinalIgnoreCase);
    Task SaveSport() => Change("Sport", sport.Name, async (db, p) =>
    {
        Validation.SportSettings(sport);
        Require(!await db.Sports.AnyAsync(x => x.Name == sport.Name && x.Id != sport.Id), "Sport name already used.");
        if (!sport.Active && sport.Id != 0)
            Require(!await db.Bookings.AnyAsync(x => x.SportId == sport.Id && x.End > Now && (x.Status == "Confirmed" || x.Status == "Pending")), "Resolve upcoming bookings before deactivating this sport.");
        if (sport.Id == 0) db.Add(sport); else db.Entry(await db.Sports.SingleAsync(s => s.Id == sport.Id)).CurrentValues.SetValues(sport);
    }, true);
    async Task SaveVenue()
    {
        await Change("Facility", venue.Name, async (db, p) =>
        {
            Validation.Facility(venue);
            Require(await db.Sports.AnyAsync(s => s.Id == venue.SportId && s.Minimum <= venue.Capacity), "Choose an existing sport and enough capacity for its minimum players.");
            Require(!await db.Venues.AnyAsync(v => v.Name == venue.Name && v.Id != venue.Id), "Facility name already used.");

            venue.Updated = Now;
            if (venue.Id == 0) db.Add(venue);
            else
            {
                var old = await db.Venues.SingleAsync(v => v.Id == venue.Id);
                if (old.SportId != venue.SportId || old.Capacity > venue.Capacity || old.Status != venue.Status || old.Close != venue.Close || old.Open != venue.Open)
                    Require(!await db.Bookings.AnyAsync(b => b.VenueId == venue.Id && b.End > Now && (b.Status == "Pending" || b.Status == "Confirmed")), "Resolve upcoming bookings before changing availability.");
                db.Entry(old).CurrentValues.SetValues(venue);
            }
        }, true); if (message.StartsWith("Saved")) venue = new() { SportId = 1 };
    }

    List<Booking> schedule = [];
    List<Closure> blocks = [];
    DateTime date = Local(DateTime.UtcNow).Date, slot, blockStart = Local(DateTime.UtcNow).Date.AddDays(1), blockEnd = Local(DateTime.UtcNow).Date.AddDays(2);
    bool week;
    string purpose = "Practice", closureReason = "";
    int teamId;
    Task Book() => Change("Book", chosen.ToString(), (db, p) => Reservations.Reserve(db, p, chosen, slot, purpose, null, purpose == "Team" ? teamId : null));
    Task Block() => Change("Closure", chosen.ToString(), async (db, p) =>
    {
        var a = Utc(blockStart); var b = Utc(blockEnd);
        Require(b > a && b > Now && closureReason.Trim() != "" && !await db.Closures.AnyAsync(c => c.VenueId == chosen && c.Start < b && c.End > a) && !await db.Bookings.AnyAsync(x => x.VenueId == chosen && (x.Status == "Pending" || x.Status == "Confirmed") && x.Start < b && x.End > a), "Enter a reason and a valid period without reservations.");
        db.Closures.Add(new() { VenueId = chosen, Start = a, End = b, Reason = closureReason });
    }, true, closureReason);
    Task Unblock(int key) => Change("Reopen", key.ToString(), async (db, p) => db.Remove(await db.Closures.SingleAsync(c => c.Id == key)), true);
    readonly Dictionary<int, Decision> decisions = [];
    sealed class Decision { public string Reason { get; set; } = ""; public DateTime? Move { get; set; } }
    Decision ForBooking(int key) => decisions.TryGetValue(key, out var item) ? item : decisions[key] = new();
    async Task Decide(int key, string status)
    {
        var reason = status is "Cancelled" or "Rejected" ? ForBooking(key).Reason.Trim() : "";
        await Change(status, key.ToString(), async (db, p) =>
            await Reservations.Transition(db, await db.Bookings.Include(b => b.Venue).ThenInclude(v => v.Sport).SingleAsync(b => b.Id == key), p, admin, status, reason), false, reason);
        if (message.StartsWith("Saved")) decisions.Remove(key);
    }
    Task Move(int key) => Change("Move", key.ToString(), async (db, p) =>
    {
        var b = await db.Bookings.Include(x => x.Owner).SingleAsync(x => x.Id == key);
        var move = ForBooking(key).Move ?? throw new Refused("Select a new time.");
        Require(b.Active() && b.Start > Now && Utc(move) > Now && (admin || b.OwnerId == id));
        if (admin) await Reservations.Reserve(db, b.Owner, b.VenueId, Utc(move), b.Purpose, b, b.TeamId);
        else await Reservations.RequestMove(db, b, p, Utc(move));
    });


}

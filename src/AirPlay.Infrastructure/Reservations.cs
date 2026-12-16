using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

// Invoke inside Store.Gate, using a fresh context per command.
public static class Reservations
{
    public static void Notify(this Store db, string user, string text) => db.Notices.Add(new() { PlayerId = user, Body = text });
    public static async Task<bool> Busy(Store db, string user, DateTime start, DateTime end, int except = 0) =>
    await db.Bookings.AnyAsync(b => b.Id != except && b.OwnerId == user && (b.Status == "Confirmed" || b.Status == "Pending") && b.Start < end && b.End > start)
    || await db.Seats.AnyAsync(s => s.PlayerId == user && s.Status == "Joined" && s.GameId != null && !s.Game!.Cancelled && s.Game.BookingId != except && s.Game.Booking.Start < end && s.Game.Booking.End > start);
    public static async Task Reserve(Store db, Player owner, int venueId, DateTime start, string purpose, Booking? old = null, int? team = null)
        => await ValidateAndSave(db, owner, venueId, start, purpose, old, team, false);

    public static async Task RequestMove(Store db, Booking booking, Player actor, DateTime start)
    {
        Require(booking.OwnerId == actor.Id);
        await ValidateAndSave(db, actor, booking.VenueId, start, booking.Purpose, booking, booking.TeamId, true);
    }

    internal static async Task<(Venue Venue, DateTime Now, DateTime End)> CheckSlot(Store db, Player owner, int venueId, DateTime start, string purpose, Booking? old, int? team)
    {
        var v = await db.Venues.Include(x => x.Sport).SingleOrDefaultAsync(x => x.Id == venueId)
            ?? throw new Refused("Choose an existing facility.");
        var now = DateTime.UtcNow;
        Require(!(owner.BookingUntil > now), owner.BookingMessage());
        Require(start > now && start <= now.AddDays(v.Window), "Choose a time within the advance window.");
        var end = start.AddMinutes(v.Minutes);
        var day = Utc(Local(start).Date);
        var offset = (start - day).TotalMinutes - v.Open * 60;
        int except = old?.Id ?? 0;
        Require(!owner.Suspended() && v.Status == "Available" && v.Sport.Active, "Facility or account unavailable.");
        Require(start > now && start >= now.AddMinutes(v.Notice) && start <= now.AddDays(v.Window) && offset >= 0 && offset % v.Minutes == 0 && end <= day.AddHours(v.Close), "Outside booking hours, notice period or advance window.");
        Require(!await db.Closures.AnyAsync(c => c.VenueId == venueId && c.Start < end && c.End > start), "Blocked for maintenance.");
        var active = db.Bookings.Where(b => b.Id != except && (b.Status == "Confirmed" || b.Status == "Pending"));
        Require(!await active.AnyAsync(b => b.VenueId == venueId && b.Start < end && b.End > start) && !await Busy(db, owner.Id, start, end, except), "That time is already reserved or conflicts with your schedule.");
        Require(await active.CountAsync(b => b.OwnerId == owner.Id && b.End > now) < v.Limit && await active.CountAsync(b => b.OwnerId == owner.Id && b.Start >= day && b.Start < day.AddDays(1)) < v.Daily, "Active or daily booking limit reached.");
        if (team != null) Require(await db.Teams.AnyAsync(t => t.Id == team && t.CaptainId == owner.Id && !t.Archived && t.SportId == v.SportId));
        Require(team == null ? purpose is "Public match" or "Private match" or "Practice" : purpose == "Team", "Choose a valid purpose and team.");
        return (v, now, end);
    }

    static async Task ValidateAndSave(Store db, Player owner, int venueId, DateTime start, string purpose, Booking? old, int? team, bool requestOnly)
    {
        var (v, now, end) = await CheckSlot(db, owner, venueId, start, purpose, old, team);
        int except = old?.Id ?? 0;
        var b = old ?? new Booking { OwnerId = owner.Id, VenueId = v.Id, SportId = v.SportId, Purpose = purpose, TeamId = team, Status = v.Approval ? "Pending" : "Confirmed" };
        if (old == null) db.Add(b);
        else
        {
            Require(old.Active() && old.VenueId == venueId && old.OwnerId == owner.Id && old.Start > now);
            Require(old.Status != "Pending" || old.Created > now.AddHours(-24), "This booking request expired.");
            Require(old.Start != start, "Select a different time.");
            foreach (var player in await db.Seats.Where(s => s.Game!.BookingId == except && s.Status == "Joined" && s.PlayerId != owner.Id).Select(s => s.PlayerId).ToListAsync())
            {
                Require(!await Busy(db, player, start, end, except), "Participant schedule conflict.");
                if (!requestOnly) db.Notify(player, "Match moved to " + Local(start));
            }
            if (requestOnly)
            {
                old.Requested = start;
                old.Updated = now;
                return;
            }
            var game = await db.Games.SingleOrDefaultAsync(g => g.BookingId == except);
            if (game != null) game.Reminded = false;
        }
        b.Start = start; b.End = end; b.Updated = now; b.Requested = null; b.Reminded = false;
        db.Notify(owner.Id, $"{v.Name} · {Local(start):g} · {b.Status}");
    }
    public static async Task Transition(Store db, Booking b, Player actor, bool admin, string status, string reason)
    {
        var now = DateTime.UtcNow;
        Require(!actor.Suspended() && b.Active() && (admin || b.OwnerId == actor.Id));
        Require(b.Status != "Pending" || b.Created > now.AddHours(-24), "This booking request expired.");
        if (status == "Confirmed")
            Require(!await db.Users.AnyAsync(p => p.Id == b.OwnerId && (p.Until > now || p.BookingUntil > now)), "This account has a booking restriction or suspension.");
        Require(status switch
        {
            "Cancelled" => b.Start > now && (admin || now <= b.Start.AddMinutes(-b.Venue.Deadline)),
            "Confirmed" or "Rejected" => admin && b.Status == "Pending" && actor.Id != b.OwnerId && b.Start > now,
            "Completed" or "No-show" => admin && b.Status == "Confirmed" && b.End <= now,
            _ => false
        }, "Invalid transition or cancellation deadline passed.");
        Require(!admin || status is not ("Rejected" or "Cancelled") || reason.Trim() != "", "Enter a reason.");
        b.Status = status; b.Reason = reason; b.Reviewer = actor.Id; b.Updated = now;
        db.Notify(b.OwnerId, $"AP-{b.Id} · {status} {reason}");
        if (status is "Cancelled" or "Rejected" or "No-show") await CancelGame(db, b.Id);
    }
    public static async Task CancelGame(Store db, int booking)
    {
        var g = await db.Games.SingleOrDefaultAsync(g => g.BookingId == booking);
        if (g == null) return;
        g.Cancelled = true;
        foreach (var r in await db.Seats.Where(r => r.GameId == g.Id).ToListAsync())
        {
            db.Notify(r.PlayerId, g.Title + " cancelled"); if (r.Status == "Invited") { r.Invitation = "Cancelled"; r.Responded = DateTime.UtcNow; }
            r.Status = "Cancelled";
        }
    }
}

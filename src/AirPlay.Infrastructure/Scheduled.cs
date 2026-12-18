using Microsoft.EntityFrameworkCore;
namespace AirPlay;

public static class Scheduled
{
    public static async Task Tick(Store db)
    {
        var now = DateTime.UtcNow;
        foreach (var b in await db.Bookings.Include(b => b.Owner).Where(b => b.Status == "Pending" && (b.Start <= now || b.Created <= now.AddHours(-24)) || b.Status == "Confirmed" && (b.End <= now.AddHours(-24) || !b.Reminded && b.Start <= now.AddHours(1))).ToListAsync())
        {
            if (b.Status == "Pending")
            {
                b.Status = "Expired"; db.Audits.Add(new Audit { Action = "Booking status changed", Target = "Booking #" + b.Id, Detail = "Pending -> Expired" });
                db.Notify(b.OwnerId, $"AP-{b.Id} expired"); await Reservations.CancelGame(db, b.Id);
            }
            else if (b.End <= now.AddHours(-24))
            {
                b.Status = "Completed"; db.Audits.Add(new Audit { Action = "Booking status changed", Target = "Booking #" + b.Id, Detail = "Confirmed -> Completed" });
            }
            else { b.Reminded = true; if (b.Start > now && b.Owner.Alerts) db.Notify(b.OwnerId, $"AP-{b.Id} starts within an hour."); }
        }
        var expired = await db.Seats.Where(s => (s.Status == "Invited" || s.Status == "Offered") && (s.Expires <= now || s.GameId != null && s.Game!.Booking.Start <= now)).ToListAsync();
        foreach (var r in expired)
        {
            var previous = r.Status;
            if (r.Status == "Invited") { r.Invitation = "Expired"; r.Responded = now; }
            r.Status = "Expired";
            db.Audits.Add(new Audit { Action = "Roster status changed", Target = "Seat #" + r.Id, Detail = $"{previous} -> Expired" });
            db.Notify(r.PlayerId, "Invitation or waitlist offer expired.");
        }
        var keys = expired.Select(s => s.GameId).ToArray();
        var due = await db.Games.Include(g => g.Booking).Where(g => !g.Cancelled && g.Booking.Status == "Confirmed"
            && g.Booking.Start > now && (keys.Contains(g.Id) || !g.Reminded && g.Booking.Start <= now.AddHours(1))).ToListAsync();
        var ids = due.Select(g => g.Id).ToArray();
        var rosters = (await db.Seats.Where(s => s.GameId != null && ids.Contains(s.GameId.Value)
                && (s.Status == "Joined" || s.Status == "Waiting" || s.Status == "Offered"))
            .Select(s => new { Seat = s, Remind = s.Player.Alerts && (s.Player.Until == null || s.Player.Until <= now) })
            .ToListAsync()).ToLookup(s => s.Seat.GameId);
        foreach (var g in due)
        {
            var seats = rosters[g.Id];
            Rosters.Promote(db, g, seats.Select(x => x.Seat).ToList());
            if (!g.Reminded && g.Booking.Start <= now.AddHours(1))
            {
                g.Reminded = true;
                foreach (var s in seats.Where(s => s.Seat.Status == "Joined" && s.Remind))
                    db.Notify(s.Seat.PlayerId, g.Title + " starts within an hour.");
            }
        }
        foreach (var a in await db.Bulletins.Where(a => !a.Sent && a.Start <= now && a.End > now).ToListAsync())
        {
            var admins = from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where r.Name == "ADMIN" select ur.UserId;
            foreach (var user in await db.Users.Where(p => a.Audience == "Everyone" || (a.Audience == "Administrators" ? admins.Contains(p.Id) : !admins.Contains(p.Id))).Select(p => p.Id).ToListAsync()) db.Notify(user, a.Title);
            a.Sent = true;
        }
    }
}



using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

public static class Rosters
{
    public static async Task Publish(Store db, Player p, Game g)
    {
        var b = await db.Bookings.Include(b => b.Sport).Include(b => b.Venue).SingleOrDefaultAsync(b => b.Id == g.BookingId) ?? throw new Refused("Choose a confirmed booking.");
        Require(!p.Suspended() && b.Sport.Active && b.OwnerId == p.Id && b.Status == "Confirmed" && b.Start > DateTime.UtcNow && !await db.Games.AnyAsync(x => x.BookingId == b.Id), "Select an unused confirmed booking.");
        Validation.Match(g, b);
        db.Add(g); db.Seats.Add(new() { Game = g, Player = p, Status = "Joined" });
    }
    public static IQueryable<Seat> Roster(Store db, int key, bool team) => team ? db.Seats.Where(x => x.TeamId == key) : db.Seats.Where(x => x.GameId == key);
    public static async Task Update(Store db, Player actor, int key, bool team, string target, string action, string position = "", string note = "")
    {
        Require(!actor.Suspended(), "This account is unavailable.");
        var now = DateTime.UtcNow;
        var g = team ? null : await db.Games.Include(g => g.Booking).SingleAsync(g => g.Id == key);
        var t = team ? await db.Teams.SingleAsync(t => t.Id == key) : null;
        Require(team ? !t!.Archived : !g!.Cancelled && g.Booking.Start > now && g.Booking.Status == "Confirmed", "Registration closed.");
        var owner = team ? t!.CaptainId : g!.Booking.OwnerId;
        var title = team ? t!.Name : g!.Title;
        bool manager = actor.Id == owner;
        bool self = actor.Id == target;
        var person = await db.Users.SingleAsync(x => x.Id == target);
        var list = await Roster(db, key, team).ToListAsync();
        var seat = list.SingleOrDefault(x => x.PlayerId == target);
        var previous = seat?.Status ?? "None";
        bool free = team ? list.Count(x => x.Status == "Joined") < t!.MemberLimit : list.Count(x => x.Status is "Joined" or "Offered") < g!.Capacity + g.Subs;
        bool fresh = seat == null || seat.Status is "Left" or "Declined" or "Expired";
        if (fresh)
        {
            Require(action is "Invite" or "Join", "Membership no longer pending.");
            if (seat == null) { seat = new Seat { PlayerId = target, GameId = team ? null : key, TeamId = team ? key : null }; db.Add(seat); }
            seat.Created = now; seat.Side = ""; seat.Position = position;
        }
        var r = seat!;
        if (action == "Invite")
        {
            Validation.Text(note, "invitation message", 240, true);
            Require(!person.Suspended(), "This account is unavailable.");
            Require(await db.Seats.CountAsync(x => x.SenderId == actor.Id && x.Sent > now.AddMinutes(-5)) < 15, "Invitation limit reached. Try again later.");
            Require(!r.Sent.HasValue || r.Sent.Value <= now.AddMinutes(-1), "Please wait before inviting again.");
        }
        if (team && action is "Join" or "Approve") Require(free && t!.Recruiting, "Team is full or recruitment is closed.");
        if (action is "Accept" or "Decline" && r.Expires <= now) throw new Refused("Invitation or offer expired.");
        if (!team && action is "Join" or "Approve")
            Require(!person.Suspended() && !await Reservations.Busy(db, target, g!.Booking.Start, g.Booking.End), "Player unavailable at this time.");
        var next = action switch
        {
            "Invite" when manager && !self && fresh && person.Visible => "Invited",
            "Join" when self && fresh && (team ? !t!.Private : !g!.Private && g.Policy != "Invite") => team || g!.Policy == "Approval" ? "Requested" : free ? "Joined" : "Waiting",
            "Accept" when self && (r.Status is "Invited" or "Offered") && r.Expires > now && (free || r.Status == "Offered") => "Joined",
            "Decline" when self && (r.Status is "Invited" or "Offered") => "Declined",
            "Approve" when manager && r.Status == "Requested" => free ? "Joined" : "Waiting",
            "Remove" when manager && !self && !fresh => "Declined",
            "Leave" when self && !manager && !fresh => "Left",
            "Transfer" when team && manager && !self && r.Status == "Joined" => "Joined",
            _ => throw new Refused("Not authorized, duplicate, expired or full.")
        };
        if (next == "Joined")
        {
            Require(!person.Suspended() && (team || !await Reservations.Busy(db, target, g!.Booking.Start, g.Booking.End)), "Player unavailable at this time.");
            if (action == "Transfer") t!.CaptainId = target;
        }
        if (next == "Invited")
        {
            r.SenderId = actor.Id; r.Sent = now; r.Note = note; r.Invitation = "Pending"; r.Responded = null;
        }
        else if (r.Status == "Invited")
        {
            r.Invitation = action == "Accept" ? "Accepted" : action == "Remove" ? "Withdrawn" : "Declined"; r.Responded = now;
        }
        r.Status = next; r.Updated = now; r.Expires = next == "Invited" ? now.AddHours(24) : null;
        db.Audits.Add(new Audit { ActorId = actor.Id, Action = action == "Transfer" ? "Team captain transferred" : "Roster status changed",
            Target = "Seat " + (r.Id == 0 ? target : "#" + r.Id), Detail = $"{previous} -> {next}" });
        db.Notify(target, title + " · " + (action == "Transfer" ? "You are captain" : next));
        if (!manager) db.Notify(owner, title + " · " + person.Name + " · " + next);
        if (!team)
        {
            if (!list.Contains(r)) list.Add(r);
            if (next is "Left" or "Declined") Promote(db, g!, list);
            foreach (var row in list.Where(x => x.Status == "Joined").OrderBy(x => x.Substitute).ThenBy(x => x.Updated).Select((x, i) => (x, i))) row.x.Substitute = row.i >= g!.Capacity;
        }
    }
    public static void Promote(Store db, Game g, List<Seat> seats)
    {
        var available = g.Capacity + g.Subs - seats.Count(s => s.Status is "Joined" or "Offered");
        foreach (var r in seats.Where(x => x.Status == "Waiting").OrderBy(x => x.Updated).Take(available))
        {
            r.Status = "Offered"; r.Expires = DateTime.UtcNow.AddMinutes(30); db.Notify(r.PlayerId, g.Title + " · Spot offered for 30 minutes");
            db.Audits.Add(new Audit { Action = "Roster status changed", Target = "Seat " + (r.Id == 0 ? r.PlayerId : "#" + r.Id), Detail = "Waiting -> Offered" });
        }
    }
    public static IQueryable<Seat> ChatMemberships(Store db, string user) =>
        db.Seats.Where(s => s.PlayerId == user && s.GameId != null && s.Status == "Joined"
            && !s.Game!.Cancelled && (s.Game.Booking.Status == "Confirmed" || s.Game.Booking.Status == "Completed"));

    public static async Task ReportPost(Store db, Player actor, int key)
    {
        Require(!actor.Suspended());
        var joined = ChatMemberships(db, actor.Id);
        var post = await db.Posts.SingleOrDefaultAsync(x => x.Id == key && !x.Hidden && x.AuthorId != actor.Id
            && joined.Any(s => s.GameId == x.GameId)) ?? throw new Refused("Message unavailable.");
        db.Tickets.Add(new() { AuthorId = actor.Id, Kind = "Chat report", Subject = $"Message #{key} in match #{post.GameId}", Body = post.Body });
    }

    public static async Task Chat(Store db, Player actor, int key, string body)
    {
        Require(!actor.Suspended());
        Require(body.Trim() != "" && body.Length <= 1000, "Write up to 1000 characters.");
        Require(await ChatMemberships(db, actor.Id).AnyAsync(r => r.GameId == key));
        Require(!await db.Posts.AnyAsync(x => x.AuthorId == actor.Id && x.Created > DateTime.UtcNow.AddSeconds(-2)), "Wait a moment before posting.");
        db.Posts.Add(new() { GameId = key, Author = actor, Body = body.Trim() });
    }
}

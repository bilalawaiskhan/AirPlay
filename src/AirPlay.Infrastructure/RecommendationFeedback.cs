using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

public static class RecommendationFeedback
{
    // Called under Store.Gate with the current session actor.
    public static async Task Save(Store db, Player actor, string key, string choice, int teamId = 0)
    {
        Require(!actor.Suspended() && choice is "Dismiss" or "Helpful" or "Undo");
        var previous = await db.Ratings.Where(r => r.PlayerId == actor.Id && r.Target == key)
            .OrderByDescending(r => r.Id).FirstOrDefaultAsync();
        if (choice == "Undo")
        {
            Require(previous?.Choice is "Dismiss" or "Helpful", "No feedback to undo.");
            db.Ratings.Add(new() { PlayerId = actor.Id, Target = key, Choice = choice });
            return;
        }
        Require(previous?.Choice != "Dismiss" && previous?.Choice != choice, "Already rated.");
        var now = DateTime.UtcNow;
        const string unavailable = "This recommendation is no longer available.";
        if (key.StartsWith('P'))
        {
            var target = key[1..];
            Require(target != actor.Id && await db.Users.AnyAsync(p => p.Id == target && p.Visible
                && p.Department != "" && (p.Until == null || p.Until <= now)), unavailable);
        }
        else if (key.StartsWith('M') && int.TryParse(key[1..], out int gameId))
        {
            var game = await db.Games.Include(g => g.Booking).SingleOrDefaultAsync(g => g.Id == gameId)
                ?? throw new Refused(unavailable);
            var roster = await db.Seats.Where(s => s.GameId == gameId).ToArrayAsync();
            Require(Recommendations.Eligible(actor, game, roster, now,
                await Reservations.Busy(db, actor.Id, game.Booking.Start, game.Booking.End)), unavailable);
        }
        else if (key.StartsWith('S') && key[1..].Split('/') is [var court, var time]
            && int.TryParse(court, out int venueId) && long.TryParse(time, out long ticks)
            && ticks > now.Ticks && ticks <= now.AddDays(8).Ticks)
        {
            await Reservations.CheckSlot(db, actor, venueId, new DateTime(ticks, DateTimeKind.Utc),
                teamId == 0 ? "Practice" : "Team", null, teamId == 0 ? null : teamId);
        }
        else throw new Refused(unavailable);
        db.Ratings.Add(new() { PlayerId = actor.Id, Target = key, Choice = choice });
    }
}

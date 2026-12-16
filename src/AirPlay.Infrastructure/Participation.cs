using Microsoft.EntityFrameworkCore;
namespace AirPlay;

public static class Participation
{
    public static async Task<Dictionary<string, SharedHistory>> WithTeammates(
        Store db, Player actor, string[] candidates, DateTime now)
    {
        Rules.Require(!(actor.Until > now));
        if (candidates.Length == 0) return [];
        var attended = db.Seats.Where(s => s.PlayerId == actor.Id && s.Status == "Joined"
            && s.Attendance == "Present" && s.GameId != null && !s.Game!.Cancelled
            && s.Game.Booking.End <= now && (s.Game.Booking.Status == "Completed" || s.Game.Booking.Status == "Confirmed"))
            .Select(s => s.GameId);
        return await db.Seats.Where(s => s.PlayerId != actor.Id && candidates.Contains(s.PlayerId)
                && s.Player.Visible && s.Player.Department != "" && (s.Player.Until == null || s.Player.Until <= now)
                && s.Status == "Joined" && s.GameId != null && attended.Contains(s.GameId)
                && (s.Attendance == "Present" || s.Attendance == "Absent"))
            .GroupBy(s => s.PlayerId)
            .Select(g => new { Id = g.Key, Present = g.Count(s => s.Attendance == "Present"), Marked = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => new SharedHistory(x.Present, x.Marked));
    }
}

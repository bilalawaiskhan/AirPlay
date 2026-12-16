using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

public static class TeamFormation
{
    // The caller holds Store.Gate and supplies the authenticated actor.
    public static async Task Apply(Store db, Player actor, int gameId, IRecommendations ai, int? switchSeat = null)
    {
        var now = DateTime.UtcNow;
        Require(!actor.Suspended() && await db.Games.AnyAsync(g => g.Id == gameId && !g.Cancelled
            && g.Booking.OwnerId == actor.Id && g.Booking.Status == "Confirmed" && g.Booking.Start > now),
            "Only the organizer of an upcoming confirmed match can change sides.");
        var rows = await db.Seats.Include(s => s.Player)
            .Where(s => s.GameId == gameId && s.Status == "Joined" && !s.Substitute)
            .OrderBy(s => s.Id).ToArrayAsync();
        if (switchSeat.HasValue)
        {
            var row = rows.SingleOrDefault(s => s.Id == switchSeat)
                ?? throw new Refused("Choose an active starter.");
            Require(!row.Player.Suspended() && row.Side is "Blue" or "Green", "Balance the active roster first.");
            row.Side = row.Side == "Blue" ? "Green" : "Blue";
            return;
        }
        var sides = ai.Balance(rows.Select(s => s.Player).ToArray());
        for (int i = 0; i < rows.Length; i++) rows[i].Side = sides[i];
    }
}

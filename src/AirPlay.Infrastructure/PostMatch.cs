using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

public static class PostMatch
{
    public static Task<bool> IsAdmin(Store db, string id) =>
        (from membership in db.UserRoles join role in db.Roles on membership.RoleId equals role.Id
         where membership.UserId == id && role.Name == "ADMIN" select membership).AnyAsync();

    public static bool Finished(Game g, DateTime now) => !g.Cancelled && g.Booking.End <= now
        && g.Booking.Status is "Confirmed" or "Completed";

    static async Task Authorize(Store db, Player actor, Game g)
    {
        Require(!actor.Suspended() && Finished(g, DateTime.UtcNow)
            && (g.Booking.OwnerId == actor.Id || await IsAdmin(db, actor.Id)), "Only the organizer or an administrator can correct a finished match.");
    }

    public static string Outcome(string score)
    {
        var parts = score.Split('-', ':', '–');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var blue) || !int.TryParse(parts[1], out var green)) return "";
        return blue == green ? "Draw" : blue > green ? "Blue wins" : "Green wins";
    }

    public static async Task Record(Store db, Player actor, int key, string score, string notes)
    {
        var game = await db.Games.Include(g => g.Booking).SingleAsync(g => g.Id == key);
        await Authorize(db, actor, game);
        Validation.Score(score.Trim());
        Require(Outcome(score) != "", "Enter two valid whole numbers.");
        Validation.Text(notes, "match notes", 1000, true);
        game.Result = score.Trim();
        game.ResultNotes = notes.Trim();
        game.Updated = DateTime.UtcNow;
        db.Audits.Add(new Audit { ActorId = actor.Id, Action = "Match result recorded", Target = "Game #" + game.Id, Detail = game.Result });
    }

    public static async Task Mark(Store db, Player actor, int key, string status)
    {
        Require(status is "Present" or "Absent" or "Excused" or "Unrecorded");
        var seat = await db.Seats.Include(s => s.Game!).ThenInclude(g => g.Booking)
            .SingleOrDefaultAsync(s => s.Id == key && s.GameId != null && s.Status == "Joined")
            ?? throw new Refused("Choose a joined participant.");
        await Authorize(db, actor, seat.Game!);
        var value = status == "Unrecorded" ? "" : status;
        Require(value != seat.Attendance, "Attendance is unchanged.");
        db.Audits.Add(new Audit { ActorId = actor.Id, Action = "Attendance changed", Target = "Seat #" + seat.Id, Detail = $"{(seat.Attendance == "" ? "Unrecorded" : seat.Attendance)} -> {status}" });
        seat.Attendance = value;
        db.Notify(seat.PlayerId, $"Attendance for {seat.Game!.Title} · {status}");
    }
}

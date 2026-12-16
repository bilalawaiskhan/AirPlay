using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

public static class PostMatch
{
    public static Task<bool> IsAdmin(Store db, string id) =>
        (from membership in db.UserRoles join role in db.Roles on membership.RoleId equals role.Id
         where membership.UserId == id && role.Name == "Administrator" select membership).AnyAsync();

    public static bool Finished(Game g, DateTime now) => !g.Cancelled && g.Booking.End <= now
        && g.Booking.Status is "Confirmed" or "Completed";

    static async Task Authorize(Store db, Player actor, Game g)
    {
        Require(!actor.Suspended() && Finished(g, DateTime.UtcNow)
            && (g.Booking.OwnerId == actor.Id || await IsAdmin(db, actor.Id)), "Only the organizer or an administrator can correct a finished match.");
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
        seat.Attendance = value;
        db.Notify(seat.PlayerId, $"Attendance for {seat.Game!.Title} · {status}");
    }
}

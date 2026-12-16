using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

public static class StudentDirectory
{
    public static async Task<List<Player>> Search(Store db, Player actor, string term, string department, string status, int page)
    {
        Require(!actor.Suspended() && await PostMatch.IsAdmin(db, actor.Id) && page >= 0);
        var now = DateTime.UtcNow;
        var users = db.Users.AsNoTracking().Where(p => p.Id != actor.Id
            && (term == "" || p.Name.Contains(term) || p.Registration.Contains(term) || p.Email!.Contains(term))
            && (department == "" || p.Department == department));
        if (status == "Suspended") users = users.Where(p => p.Until > now);
        if (status == "Active") users = users.Where(p => p.Until == null || p.Until <= now);
        return await users.OrderBy(p => p.Name).ThenBy(p => p.Id).Skip(page * 25).Take(26).ToListAsync();
    }

    public record Entry(DateTime Start, string Title, string Status);
    public static async Task<List<Entry>> History(Store db, Player actor, string user, int page)
    {
        Require(!actor.Suspended() && await PostMatch.IsAdmin(db, actor.Id) && page >= 0);
        var bookings = db.Bookings.Where(b => b.OwnerId == user)
            .Select(b => new { b.Start, Title = b.Venue.Name, b.Status, Type = "Booking", b.Id });
        var games = db.Seats.Where(s => s.PlayerId == user && s.GameId != null)
            .Select(s => new { s.Game!.Booking.Start, s.Game.Title, Status = s.Game.Cancelled ? "Cancelled" : s.Status + " " + s.Attendance, Type = "Match", s.Id });
        return await bookings.Concat(games).OrderByDescending(x => x.Start).ThenBy(x => x.Type).ThenBy(x => x.Id)
            .Skip(page * 10).Take(11).Select(x => new Entry(x.Start, x.Type + " · " + x.Title, x.Status)).ToListAsync();
    }
}

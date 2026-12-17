using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

public static class SessionAccess
{
    public const string Denied = "Session ended or restricted. Sign in again.";

    public static async Task<Player> Verify(Store db, string id, string stamp, long expires, string role)
    {
        Require(id.Length != 0 && stamp.Length != 0 && expires <= DateTime.MaxValue.Ticks && expires > DateTime.UtcNow.Ticks, Denied);
        var user = await db.Users.SingleOrDefaultAsync(p => p.Id == id) ?? throw new Refused(Denied);
        Require(Allowed(user.Email, user.EmailConfirmed) && !user.Suspended() && user.SecurityStamp == stamp, Denied);
        var roles = await (from m in db.UserRoles join r in db.Roles on m.RoleId equals r.Id
                           where m.UserId == user.Id select r.Name).ToListAsync();
        Require(roles.Count == 1 && roles.Contains(role), Denied);
        return user;
    }
    public static Task<Player> Verify(Store db, string id, string stamp, long expires, bool administrator) =>
        Verify(db, id, stamp, expires, administrator ? "ADMIN" : "STUDENT");
}

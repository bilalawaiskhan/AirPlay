using static AirPlay.Rules;
namespace AirPlay;

public static class BookingRestrictions
{
    public static async Task Set(Store db, Player actor, Player target, DateTime? until, string reason)
    {
        Require(!actor.Suspended() && target.Id != actor.Id && await PostMatch.IsAdmin(db, actor.Id));
        var now = DateTime.UtcNow;
        Validation.Text(reason, "a reason", 500);
        Require(until == null ? target.BookingUntil > now : until > now && !(target.BookingUntil > now),
            "Choose a valid restriction and future end date.");
        target.BookingUntil = until;
        target.BookingReason = until == null ? null : reason.Trim();
        db.Notify(target.Id, until == null ? "Booking access restored." : target.BookingMessage());
    }
}

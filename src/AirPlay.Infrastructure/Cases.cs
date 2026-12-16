using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

public static class Cases
{
    public static async Task Review(Store db, Player actor, int key, string state, string reply)
    {
        Require(!actor.Suspended() && await PostMatch.IsAdmin(db, actor.Id));
        Require(state is "In review" or "Resolved" or "Dismissed");
        Validation.Text(reply, "a reply", 4000);
        var ticket = await db.Tickets.SingleAsync(t => t.Id == key);
        Require(ticket.AuthorId != actor.Id && ticket.Status is "Open" or "In review", "This case cannot be reviewed.");
        Require(ticket.AssignedToId == null || ticket.AssignedToId == actor.Id
            || !await PostMatch.IsAdmin(db, ticket.AssignedToId)
            || await db.Users.AnyAsync(p => p.Id == ticket.AssignedToId && p.Until > DateTime.UtcNow),
            "Another administrator is handling this case.");
        ticket.AssignedToId = actor.Id;
        ticket.Status = state;
        ticket.Response = reply.Trim();
        ticket.Updated = DateTime.UtcNow;
        if (state != "In review") ticket.ResolvedAt = ticket.Updated;
        db.Notify(ticket.AuthorId, $"Support #{key} · {state}");
    }
}

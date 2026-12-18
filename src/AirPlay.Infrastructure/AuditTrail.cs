using Microsoft.EntityFrameworkCore;
namespace AirPlay;

public static class AuditTrail
{
    // Use the caller's transaction so generated keys and their audit entries commit together.
    public static async Task Save(Store db, Player actor, string action, string reason)
    {
        Rules.Require(db.Database.CurrentTransaction != null && !actor.Suspended() && await PostMatch.IsAdmin(db, actor.Id));
        var changes = db.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Where(e => e.Entity is not Notice and not Audit)
            .Select(e => new
            {
                Entry = e, Kind = e.Metadata.ClrType.Name, State = e.State,
                Fields = e.Properties.Where(p => p.IsModified && p.Metadata.Name is not ("Updated" or "SecurityStamp" or "ConcurrencyStamp"))
                    .Select(p => p.Metadata.Name).Order().ToArray()
            }).ToList();
        await db.SaveChangesAsync();
        foreach (var change in changes)
        {
            var key = string.Join(",", change.Entry.Metadata.FindPrimaryKey()!.Properties
                .Select(property => change.Entry.Property(property.Name).CurrentValue));
            string summary = change.State + (change.Fields.Length == 0 ? "" : " · " + string.Join(", ", change.Fields));
            if (reason != "" && action is "Cancelled" or "Rejected" or "Suspend" or "Reactivate" or "Pause bookings" or "Restore bookings" or "Closure" or "Attendance")
                summary += " · " + reason;
            db.Audits.Add(new Audit { ActorId = actor.Id, Action = action, Target = $"{change.Kind} #{key}", Detail = summary });
        }
        if (changes.Count == 0 && action == "Read")
            db.Audits.Add(new Audit { ActorId = actor.Id, Action = action, Target = "Notice", Detail = "Marked read" });
        await db.SaveChangesAsync();
    }

    public static async Task<List<Audit>> Page(Store db, Player actor, string term, int offset)
    {
        Rules.Require(!actor.Suspended() && await PostMatch.IsAdmin(db, actor.Id) && offset >= 0);
        return await db.Audits.AsNoTracking().Include(a => a.Actor)
            .Where(a => term == "" || a.Action.Contains(term) || a.Actor != null && a.Actor.Name.Contains(term) || a.Target.Contains(term))
            .OrderByDescending(a => a.Id).Skip(offset).Take(51).ToListAsync();
    }
}

using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;

namespace AirPlay;

public static class UniversityWorkflows
{
    public static async Task RequireRole(Store db, Player actor, params string[] allowed)
    {
        var roles = await (from ur in db.UserRoles join role in db.Roles on ur.RoleId equals role.Id
                           where ur.UserId == actor.Id select role.Name).ToListAsync();
        Require(allowed.Any(roles.Contains), "This action is restricted to authorized university staff.");
    }

    public static async Task AddFutsalCards(Store db, Player actor, int bookingId, IEnumerable<string> cardNumbers)
    {
        var booking = await db.Bookings.Include(b => b.Sport).Include(b => b.Cards).SingleOrDefaultAsync(b => b.Id == bookingId)
            ?? throw new Refused("Booking not found.");
        Require(booking.OwnerId == actor.Id && booking.Status == "Pending" && booking.Sport.Name == "Futsal",
            "Only the futsal booking owner can submit cards while the request is pending.");
        var numbers = cardNumbers.Append(actor.Registration).Select(Validation.CardNumber)
            .Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        Require(numbers.Length <= 30, "A futsal group can submit at most 30 cards.");
        var students = await (from u in db.Users.AsNoTracking()
                              where db.UserRoles.Any(m => m.UserId == u.Id && db.Roles.Any(r => r.Id == m.RoleId && r.Name == "STUDENT"))
                              select new { u.Id, u.Registration, u.Until }).ToListAsync();
        var activeCards = await db.BookingCards.Where(c => c.BookingId != bookingId
                && (c.Booking.Status == "Pending" || c.Booking.Status == "Confirmed"))
            .Select(c => c.CardNumber).ToListAsync();
        var added = 0;
        foreach (var number in numbers)
        {
            var matches = students.Where(u => Validation.CanonicalCard(u.Registration) == number).ToArray();
            if (matches.Length != 1 || matches[0].Until > DateTime.UtcNow)
                throw new Refused("Each student must have a registered university card.");
            var student = matches[0];
            Require(!activeCards.Any(card => Validation.CanonicalCard(card) == number), "This university card is already committed to another active booking.");
            var existing = booking.Cards.SingleOrDefault(c => c.StudentId == student.Id);
            if (existing == null) { db.BookingCards.Add(new BookingCard { BookingId = bookingId, StudentId = student.Id, CardNumber = number }); added++; }
            else Require(Validation.CanonicalCard(existing.CardNumber) == number, "Card details changed. Contact the Sports Office.");
        }
        if (added > 0)
        {
            db.Audits.Add(new Audit { ActorId = actor.Id, Action = "Futsal cards submitted", Target = "Booking #" + bookingId, Detail = $"Added {added} university cards" });
            await Reservations.NotifyRole(db, "SPORTS_COURT_MANAGER", $"Futsal cards submitted for booking AP-{bookingId}");
        }
    }

    public static async Task<bool> IsManager(Store db, string id) =>
        await (from m in db.UserRoles join r in db.Roles on m.RoleId equals r.Id where m.UserId == id && r.Name == "SPORTS_COURT_MANAGER" select m).AnyAsync();

    public static async Task<bool> HasRole(Store db, string id, string role) =>
        await (from m in db.UserRoles join r in db.Roles on m.RoleId equals r.Id where m.UserId == id && r.Name == role select m).AnyAsync();

    public static async Task UpdateStudentCard(Store db, Player actor, string? input)
    {
        await RequireRole(db, actor, "STUDENT");
        var number = Validation.CardNumber(input);
        if (number != Validation.CanonicalCard(actor.Registration))
        {
            Require(!await db.BookingCards.AnyAsync(c => c.StudentId == actor.Id && (c.Booking.Status == "Pending" || c.Booking.Status == "Confirmed"))
                && !await db.BasketballIssues.AnyAsync(i => i.StudentId == actor.Id && (i.Status == "Requested" || i.Status == "Issued")),
                "Resolve active bookings and equipment requests before changing your university card.");
            db.Audits.Add(new Audit { ActorId = actor.Id, Action = "University card changed", Target = "Player #" + actor.Id,
                Detail = $"{Validation.CanonicalCard(actor.Registration)} -> {number}" });
        }
        var registrations = await db.Users.Where(u => u.Id != actor.Id && u.Registration != "").Select(u => u.Registration).ToListAsync();
        Require(!registrations.Any(registration => Validation.CanonicalCard(registration) == number), "That university card number belongs to another account.");
        actor.Registration = number;
    }

    public static async Task VerifyCard(Store db, Player actor, int cardId, bool verified)
    {
        await RequireRole(db, actor, "SPORTS_COURT_MANAGER");
        var card = await db.BookingCards.Include(c => c.Booking).Include(c => c.Student).SingleOrDefaultAsync(c => c.Id == cardId)
            ?? throw new Refused("Card submission not found.");
        Require(card.Booking.Status == "Pending", "Cards can only be checked on pending bookings.");
        Require(!card.Student.Suspended() && await HasRole(db, card.StudentId, "STUDENT")
            && Validation.CardNumber(card.Student.Registration) == Validation.CanonicalCard(card.CardNumber),
            "The submitted university card no longer matches an active student account.");
        card.Verified = verified;
        card.VerifiedBy = actor.Id;
        card.VerifiedAt = DateTime.UtcNow;
        card.Booking.Updated = DateTime.UtcNow;
        db.Audits.Add(new Audit { ActorId = actor.Id, Action = verified ? "University card verified" : "University card rejected", Target = "Booking #" + card.BookingId, Detail = card.CardNumber });
    }

    public static async Task RequestBasketball(Store db, Player actor)
    {
        await RequireRole(db, actor, "STUDENT");
        Require(!actor.Suspended() && await HasRole(db, actor.Id, "STUDENT") && Validation.CardNumber(actor.Registration).Length > 0, "Register your university card before requesting equipment.");
        Require(!await db.BasketballIssues.AnyAsync(i => i.StudentId == actor.Id && (i.Status == "Requested" || i.Status == "Issued")), "You already have an open basketball request.");
        db.BasketballIssues.Add(new BasketballIssue { StudentId = actor.Id, CardNumber = Validation.CardNumber(actor.Registration), Status = "Requested" });
        db.Audits.Add(new Audit { ActorId = actor.Id, Action = "Basketball requested", Target = "Basketball equipment", Detail = actor.Registration });
        await Reservations.NotifyRole(db, "SPORTS_COURT_MANAGER", $"Basketball equipment requested by {actor.Name}");
    }

    public static async Task IssueBasketball(Store db, Player actor, int issueId)
    {
        await RequireRole(db, actor, "SPORTS_COURT_MANAGER");
        var request = await db.BasketballIssues.SingleOrDefaultAsync(i => i.Id == issueId) ?? throw new Refused("Request not found.");
        var stock = await db.BasketballInventory.SingleAsync(i => i.Item == "Basketball");
        Require(request.Status == "Requested" && request.CardVerified && request.RegisterSigned && stock.Available > 0,
            "Verify the university card, record the physical register signature and check stock before issue.");
        request.Status = "Issued"; request.IssuedAt = DateTime.UtcNow; request.IssuedBy = actor.Id; stock.Available--;
        db.Audits.Add(new Audit { ActorId = actor.Id, Action = "Basketball issued", Target = "Request #" + issueId, Detail = request.CardNumber });
    }

    public static async Task VerifyBasketballCard(Store db, Player actor, int issueId)
    {
        await RequireRole(db, actor, "SPORTS_COURT_MANAGER");
        var request = await db.BasketballIssues.Include(i => i.Student).SingleOrDefaultAsync(i => i.Id == issueId)
            ?? throw new Refused("Request not found.");
        Require(request.Status == "Requested" && !request.Student.Suspended() && await HasRole(db, request.StudentId, "STUDENT")
            && Validation.CardNumber(request.Student.Registration) == Validation.CanonicalCard(request.CardNumber), "The presented card does not match an active student account.");
        request.CardVerified = true;
        db.Audits.Add(new Audit { ActorId = actor.Id, Action = "Basketball card verified", Target = "Request #" + issueId, Detail = request.CardNumber });
    }

    public static async Task RecordRegisterSignature(Store db, Player actor, int issueId)
    {
        await RequireRole(db, actor, "SPORTS_COURT_MANAGER");
        var request = await db.BasketballIssues.SingleOrDefaultAsync(i => i.Id == issueId) ?? throw new Refused("Request not found.");
        Require(request.Status == "Requested" && request.CardVerified, "Verify the card before recording the register signature.");
        request.RegisterSigned = true;
        db.Audits.Add(new Audit { ActorId = actor.Id, Action = "Basketball register signed", Target = "Request #" + issueId });
    }

    public static async Task ReturnBasketball(Store db, Player actor, int issueId)
    {
        await RequireRole(db, actor, "SPORTS_COURT_MANAGER");
        var request = await db.BasketballIssues.SingleOrDefaultAsync(i => i.Id == issueId) ?? throw new Refused("Issue not found.");
        var stock = await db.BasketballInventory.SingleAsync(i => i.Item == "Basketball");
        Require(request.Status == "Issued" && stock.Available < stock.Total, "This equipment is not currently issued.");
        request.Status = "Returned"; request.ReturnedAt = DateTime.UtcNow; request.ReturnedTo = actor.Id; stock.Available++;
        db.Audits.Add(new Audit { ActorId = actor.Id, Action = "Basketball returned", Target = "Request #" + issueId, Detail = request.CardNumber });
    }

    public static async Task SetBasketballStock(Store db, Player actor, int total)
    {
        await RequireRole(db, actor, "ADMIN");
        Require(total >= 0, "Equipment count cannot be negative.");
        var stock = await db.BasketballInventory.SingleAsync(i => i.Item == "Basketball");
        var issued = stock.Total - stock.Available;
        Require(total >= issued, "Cannot reduce stock below the number currently issued.");
        stock.Total = total; stock.Available = total - issued;
        db.Audits.Add(new Audit { ActorId = actor.Id, Action = "Basketball stock changed", Target = "Basketball", Detail = total.ToString() });
    }

    public static async Task SetManager(Store db, Player actor, string studentId, bool enabled)
    {
        await RequireRole(db, actor, "ADMIN");
        var target = await db.Users.SingleOrDefaultAsync(p => p.Id == studentId) ?? throw new Refused("Account not found.");
        Require(!await HasRole(db, target.Id, "ADMIN"), "An administrator cannot be changed to a court manager.");
        var role = await db.Roles.SingleAsync(r => r.Name == "SPORTS_COURT_MANAGER");
        Require(target.Id != actor.Id, "You cannot change your own role.");
        var memberships = await db.UserRoles.Where(m => m.UserId == target.Id).ToListAsync();
        db.UserRoles.RemoveRange(memberships);
        if (enabled) db.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = target.Id, RoleId = role.Id });
        else
        {
            var studentRole = await db.Roles.SingleAsync(r => r.Name == "STUDENT");
            db.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = target.Id, RoleId = studentRole.Id });
        }
        target.SecurityStamp = Guid.NewGuid().ToString();
        db.Audits.Add(new Audit { ActorId = actor.Id, Action = enabled ? "Court manager authorized" : "Court manager removed", Target = "Player #" + target.Id });
    }
}

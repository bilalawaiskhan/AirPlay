using AirPlay;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public static class Bootstrap
{
    public static string DemoEmail(string name) => $"airplay-demo-{name}@{Rules.StudentDomain}";
    public static async Task InitializeAsync(IServiceProvider services, bool seed)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Store>();
        await using var tx = await db.Gate();
        foreach (var role in new[] { "STUDENT", "SPORTS_COURT_MANAGER", "ADMIN" })
            if (!await db.Roles.AnyAsync(r => r.Name == role))
                db.Roles.Add(new IdentityRole(role) { NormalizedName = role.ToUpperInvariant() });
        if (!await db.BasketballInventory.AnyAsync()) db.BasketballInventory.Add(new BasketballInventory { Item = "Basketball", Total = 0, Available = 0 });
        await db.SaveChangesAsync();

        // Never mix fixtures into an existing deployment or partially populated database.
        if (seed && !await db.Users.AnyAsync() && !await db.Venues.AnyAsync())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<Player>>();
            var students = new List<Player>();
            foreach (var name in new[] { "Student", "Player2", "Player3", "Student4", "Student5", "Student6", "Student7", "Student8" })
            {
                var player = new Player
                {
                    Name = name, Email = DemoEmail(name), UserName = "demo-" + name, Registration = "DEMO-CARD-" + name,
                    EmailConfirmed = true, Department = "Demo computing", Degree = "BS", Semester = 4,
                    Sports = "Futsal", Positions = name == "Player2" ? "Goalkeeper" : "Winger", Times = "15, 16, 17"
                };
                if (!(await users.CreateAsync(player)).Succeeded ||
                    !(await users.AddLoginAsync(player, new UserLoginInfo("Demo", name, "Demo"))).Succeeded ||
                    !(await users.AddToRoleAsync(player, "STUDENT")).Succeeded)
                    throw new InvalidOperationException("Could not create local fixtures.");
                students.Add(player);
            }
            var venue = new Venue { Name = "Demo • North Court", SportId = 1, Campus = "Fictional campus", Location = "Training hall", Rules = "Indoor shoes only" };
            db.Add(venue);
            db.Add(new Venue { Name = "Demo • South Court", SportId = 1, Campus = "Fictional campus", Approval = true });
            var captain = students[1];
            var team = new Team { Name = "Demo • Falcons", Captain = captain, SportId = 1 };
            db.Add(team);
            db.Seats.Add(new Seat { Team = team, Player = captain, Status = "Joined" });
            await db.SaveChangesAsync();
            var start = Rules.Utc(Rules.Local(DateTime.UtcNow).Date.AddDays(1).AddHours(16));
            await Reservations.Reserve(db, captain, venue.Id, start, "Public match");
            await db.SaveChangesAsync();
            var demoBooking = await db.Bookings.SingleAsync();
            await UniversityWorkflows.AddFutsalCards(db, captain, demoBooking.Id, students.Select(s => s.Registration));
            await db.SaveChangesAsync();
            foreach (var card in await db.BookingCards.Where(c => c.BookingId == demoBooking.Id).ToListAsync())
            { card.Verified = true; card.VerifiedBy = "demo-office"; card.VerifiedAt = DateTime.UtcNow; }
            demoBooking.Status = "Confirmed";
            await db.SaveChangesAsync();
            var game = new Game { BookingId = demoBooking.Id, Title = "Demo • Afternoon five", Positions = "Winger, Pivot" };
            await Rosters.Publish(db, captain, game);
            await db.SaveChangesAsync();
            await Rosters.Update(db, captain, team.Id, true, students[0].Id, "Invite");
            var previous = start.AddDays(-2);
            var finished = new Game
            {
                Title = "Demo • Yesterday’s game",
                Booking = new Booking
                {
                    Owner = students[0], Venue = venue, SportId = venue.SportId, Start = previous,
                    End = previous.AddHours(1), Status = "Completed", Purpose = "Public match", Reminded = true
                },
                Required = 2, Capacity = 2, Reminded = true
            };
            db.Seats.Add(new Seat { Game = finished, Player = students[0], Status = "Joined", Side = "Blue" });
            db.Seats.Add(new Seat { Game = finished, Player = students[2], Status = "Joined", Side = "Green" });
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
    }
}

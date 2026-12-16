using AirPlay;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class RegistrationTests
{
    [Fact]
    public async Task IdentityRejectsUnverifiedAndExternalAccountsBeforeSaving()
    {
        var connection = Design.Local.Replace("AirPlayAU", "AirPlayTest_" + Guid.NewGuid().ToString("N"));
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<Store>(o => o.UseSqlServer(connection));
        services.AddIdentityCore<Player>(o => o.User.RequireUniqueEmail = true)
            .AddRoles<IdentityRole>().AddEntityFrameworkStores<Store>()
            .AddUserValidator<UniversityAccountValidator>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Store>();
        await db.Database.MigrateAsync();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Player>>();
        foreach (var email in new[] { "admin@gmail.com", "admin@au.edu.pk", "a@students.au.edu.pk.fake", "a@students.au.edu.pk" })
        {
            var result = await users.CreateAsync(new Player
            {
                UserName = "admin", Email = email, EmailConfirmed = email != "a@students.au.edu.pk"
            });
            Assert.Contains(result.Errors, error => error.Code == "UniversityEmailRequired");
        }
        Assert.False(await db.Users.AnyAsync());
        var student = new Player { UserName = "valid", Email = "000000@students.au.edu.pk", EmailConfirmed = true };
        Assert.True((await users.CreateAsync(student)).Succeeded);
        Assert.False((await users.CreateAsync(new Player { UserName = "duplicate", Email = student.Email.ToUpperInvariant(), EmailConfirmed = true })).Succeeded);
        student.Email = "other@gmail.com";
        Assert.False((await users.UpdateAsync(student)).Succeeded);
        Assert.Equal("000000@students.au.edu.pk", await db.Users.Select(x => x.Email).SingleAsync());
    }
}

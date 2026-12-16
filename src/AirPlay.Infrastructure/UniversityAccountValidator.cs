using Microsoft.AspNetCore.Identity;

namespace AirPlay;

public sealed class UniversityAccountValidator : IUserValidator<Player>
{
    public Task<IdentityResult> ValidateAsync(UserManager<Player> manager, Player user) =>
        Task.FromResult(Rules.Allowed(user.Email, user.EmailConfirmed)
            ? IdentityResult.Success
            : IdentityResult.Failed(new IdentityError
            {
                Code = "UniversityEmailRequired",
                Description = $"Use a verified @{Rules.StudentDomain} email address."
            }));
}

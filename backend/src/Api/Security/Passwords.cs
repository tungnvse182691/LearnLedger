using Api.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Api.Security;

public sealed class Passwords
{
    readonly PasswordHasher<User> hasher = new(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));
    readonly User dummy = new();

    public Passwords() => dummy.PasswordHash = Hash(dummy, Guid.NewGuid().ToString());
    public string Hash(User user, string password) => hasher.HashPassword(user, password);
    public bool Verify(User? user, string password)
    {
        var candidate = user ?? dummy;
        return hasher.VerifyHashedPassword(candidate, candidate.PasswordHash, password) != PasswordVerificationResult.Failed
            && user is { EmailVerified: true };
    }
}

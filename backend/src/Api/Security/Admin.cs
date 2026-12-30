using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Api.Security;

public sealed class Admin
{
    readonly PasswordHasher<Admin> hasher = new(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));
    readonly string hash;
    public string Name { get; }

    public Admin(string name, string password)
    {
        Name = name;
        if (!InputLimits.Username(name) || !InputLimits.Password(password) || password.Length < 12)
            throw new InvalidOperationException("Kiểm tra ADMIN_USERNAME và ADMIN_PASSWORD (12–1024 ký tự).");
        hash = hasher.HashPassword(this, password);
    }

    public bool Verify(string? name, string? password) =>
        hasher.VerifyHashedPassword(this, hash, password ?? "") != PasswordVerificationResult.Failed && name == Name;
}

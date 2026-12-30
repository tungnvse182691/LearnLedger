using Api.Data;
using Api.Security;
using Microsoft.EntityFrameworkCore;

namespace Api.Features;

public static class Credentials
{
    public record Input(Guid CustomerId, string? Platform, string? Username, string? Password, string? Note);
    public record Account(Guid Id, Guid CustomerId, string Platform, string Username, string Note, DateTimeOffset UpdatedAt);

    public static IQueryable<Account> Visible(this IQueryable<Credential> credentials) =>
        credentials.Select(c => new Account(c.Id, c.CustomerId, c.Platform, c.Username, c.Note, c.UpdatedAt));

    public static void MapCredentials(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/credentials");
        group.MapGet("", (LedgerDb db) => db.Credentials.Visible().ToListAsync());
        group.MapGet("/{id:guid}/password", async (Guid id, LedgerDb db, CredentialCipher cipher) =>
        {
            var value = await db.Credentials.Where(c => c.Id == id).Select(c => c.PasswordCiphertext).FirstOrDefaultAsync();
            return value == null ? Results.NotFound() : Results.Ok(new { password = cipher.Decrypt(id, value) });
        });
        group.MapPost("", (Input input, LedgerDb db, CredentialCipher cipher) => Save(null, input, db, cipher));
        group.MapPut("/{id:guid}", (Guid id, Input input, LedgerDb db, CredentialCipher cipher) => Save(id, input, db, cipher));
        group.MapDelete("/{id:guid}", async (Guid id, LedgerDb db) =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var count = await db.Credentials.Where(c => c.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.DeletedAt, DateTimeOffset.UtcNow));
            if (count == 0) return Results.NotFound();
            await Unlink(id, db);
            await tx.CommitAsync();
            return Results.NoContent();
        });
    }

    static Task<int> Unlink(Guid id, LedgerDb db) => db.Orders.Where(o => o.CredentialId == id)
        .ExecuteUpdateAsync(s => s.SetProperty(o => o.CredentialId, (Guid?)null));

    static async Task<IResult> Save(Guid? id, Input input, LedgerDb db, CredentialCipher cipher)
    {
        if (input.CustomerId == Guid.Empty || !InputLimits.Username(input.Username) ||
            !InputLimits.Text(input.Platform, 100) || !InputLimits.Note(input.Note) ||
            !InputLimits.Password(input.Password) || (id == null && string.IsNullOrEmpty(input.Password)))
            return InputLimits.Invalid();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var c = id == null ? new Credential() : await db.Credentials.FirstOrDefaultAsync(c => c.Id == id);
        if (c == null) return Results.NotFound();
        if (!await db.Customers.AnyAsync(x => x.Id == input.CustomerId)) return Results.NotFound();
        if (id != null && c.CustomerId != input.CustomerId) await Unlink(c.Id, db);
        c.CustomerId = input.CustomerId;
        c.Platform = string.IsNullOrWhiteSpace(input.Platform) ? "Coursera" : input.Platform.Trim();
        c.Username = input.Username!.Trim();
        c.Note = input.Note ?? "";
        c.UpdatedAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrEmpty(input.Password)) c.PasswordCiphertext = cipher.Encrypt(c.Id, input.Password);
        if (id == null) db.Credentials.Add(c);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var result = new Account(c.Id, c.CustomerId, c.Platform, c.Username, c.Note, c.UpdatedAt);
        return id == null ? Results.Created($"/api/credentials/{c.Id}", result) : Results.Ok(result);
    }
}

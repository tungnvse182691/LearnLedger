using Api.Data;
using Api.Security;
using Microsoft.EntityFrameworkCore;

namespace Api.Features;

public static class Customers
{
    public record Input(string? Name, string? Contact, string? Note);

    public static void MapCustomers(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/customers");
        group.MapGet("", (LedgerDb db) => db.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync());
        group.MapGet("/{id:guid}", async (Guid id, LedgerDb db) =>
        {
            var c = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
            if (c == null) return Results.NotFound();
            return Results.Ok(new
            {
                c.Id,
                c.Name,
                c.Contact,
                c.Note,
                c.CreatedAt,
                c.UpdatedAt,
                credentials = await db.Credentials.Where(a => a.CustomerId == id).Visible().ToListAsync(),
                orders = await db.Orders.AsNoTracking().Where(o => o.CustomerId == id).ToListAsync()
            });
        });
        group.MapPost("", (Input input, LedgerDb db) => Save(null, input, db));
        group.MapPut("/{id:guid}", (Guid id, Input input, LedgerDb db) => Save(id, input, db));
        group.MapDelete("/{id:guid}", async (Guid id, LedgerDb db) =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var now = DateTimeOffset.UtcNow;
            var count = await db.Customers.Where(c => c.Id == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.DeletedAt, now));
            if (count == 0) return Results.NotFound();
            await db.Credentials.Where(c => c.CustomerId == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.DeletedAt, now));
            await db.Orders.Where(o => o.CustomerId == id).ExecuteUpdateAsync(s => s.SetProperty(o => o.DeletedAt, now));
            await tx.CommitAsync();
            return Results.NoContent();
        });
    }

    static async Task<IResult> Save(Guid? id, Input input, LedgerDb db)
    {
        if (!InputLimits.Text(input.Name, 160, required: true) || !InputLimits.Text(input.Contact, 320) ||
            !InputLimits.Note(input.Note)) return InputLimits.Invalid();
        var customer = id == null ? new Customer() : await db.Customers.FirstOrDefaultAsync(c => c.Id == id);
        if (customer == null) return Results.NotFound();
        customer.Name = input.Name!.Trim();
        customer.Contact = input.Contact ?? "";
        customer.Note = input.Note ?? "";
        customer.UpdatedAt = DateTimeOffset.UtcNow;
        if (id == null) db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return id == null ? Results.Created($"/api/customers/{customer.Id}", customer) : Results.Ok(customer);
    }
}

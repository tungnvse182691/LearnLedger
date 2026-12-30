using Api.Data;
using Api.Security;
using Microsoft.EntityFrameworkCore;

namespace Api.Features;

public static class Orders
{
    public record Input(Guid CustomerId, Guid? CredentialId, string? CourseName,
        [property: System.Text.Json.Serialization.JsonRequired] long Price, long ToolCost,
        long OtherCost, string? Status, string? PaymentStatus, long? PaidAmount, DateOnly ReceivedDate,
        DateOnly Deadline, DateOnly? CompletedDate, string? Note);

    public static string? ValidatePayment(long price, long tool, long other, string? payment, long? paid, out long collected)
    {
        collected = payment switch { "da-thu-du" => price, "da-coc" => paid ?? 0, _ => 0 };
        const long max = 999_999_999_999;
        if (price is < 0 or > max || tool is < 0 or > max || other is < 0 or > max || paid is < 0 or > max)
            return "Số tiền phải từ 0 đến 999.999.999.999 đồng.";
        return payment switch
        {
            "chua-thu" when paid is not (null or 0) => "Đơn chưa thanh toán phải có số đã thu bằng 0.",
            "da-thu-du" when paid.HasValue && paid != price => "Số đã thu phải bằng giá đơn khi đã thu đủ.",
            "da-coc" when collected <= 0 || collected >= price => "Tiền cọc phải lớn hơn 0 và nhỏ hơn giá đơn.",
            "chua-thu" or "da-coc" or "da-thu-du" => null,
            _ => "Trạng thái thanh toán không hợp lệ."
        };
    }

    public static void MapOrders(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/orders");
        group.MapGet("", (LedgerDb db) => db.Orders.AsNoTracking().OrderBy(o => o.Deadline).ToListAsync());
        group.MapPost("", (Input input, LedgerDb db, TimeProvider clock) => Save(null, input, db, clock));
        group.MapPut("/{id:guid}", (Guid id, Input input, LedgerDb db, TimeProvider clock) => Save(id, input, db, clock));
        group.MapDelete("/{id:guid}", async (Guid id, LedgerDb db) =>
        {
            var count = await db.Orders.Where(o => o.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.DeletedAt, DateTimeOffset.UtcNow));
            return count == 0 ? Results.NotFound() : Results.NoContent();
        });
    }

    static async Task<IResult> Save(Guid? id, Input input, LedgerDb db, TimeProvider clock)
    {
        if (input.CustomerId == Guid.Empty || input.CredentialId == Guid.Empty ||
            !InputLimits.Text(input.CourseName, 250, required: true) || !InputLimits.Note(input.Note))
            return InputLimits.Invalid();
        var error = ValidatePayment(input.Price, input.ToolCost, input.OtherCost, input.PaymentStatus, input.PaidAmount, out var paid);
        if (error != null) return Results.BadRequest(new { message = error });
        if (input.Status is not ("chua-lam" or "dang-lam" or "xong" or "huy"))
            return Results.BadRequest(new { message = "Tên môn hoặc trạng thái đơn không hợp lệ." });
        var completed = input.Status == "xong" ? input.CompletedDate ?? Dashboard.Today(clock) : (DateOnly?)null;
        if (input.ReceivedDate == default || input.Deadline < input.ReceivedDate || completed < input.ReceivedDate)
            return Results.BadRequest(new { message = "Hạn chót và ngày xong phải từ ngày nhận trở đi." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var o = id == null ? new Order() : await db.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (o == null) return Results.NotFound();
        if (!await db.Customers.AnyAsync(c => c.Id == input.CustomerId)) return Results.NotFound();
        if (input.CredentialId is Guid linked)
        {
            var owner = await db.Credentials.Where(c => c.Id == linked).Select(c => (Guid?)c.CustomerId).FirstOrDefaultAsync();
            if (owner == null) return Results.NotFound();
            if (owner != input.CustomerId) return Results.BadRequest(new { message = "Tài khoản không thuộc khách hàng này." });
        }
        o.CustomerId = input.CustomerId;
        o.CredentialId = input.CredentialId;
        o.CourseName = input.CourseName!.Trim();
        o.Price = input.Price;
        o.ToolCost = input.ToolCost;
        o.OtherCost = input.OtherCost;
        o.Status = input.Status;
        o.PaymentStatus = input.PaymentStatus!;
        o.PaidAmount = paid;
        o.ReceivedDate = input.ReceivedDate;
        o.Deadline = input.Deadline;
        o.CompletedDate = completed;
        o.Note = input.Note ?? "";
        if (id == null) db.Orders.Add(o);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return id == null ? Results.Created($"/api/orders/{o.Id}", o) : Results.Ok(o);
    }
}

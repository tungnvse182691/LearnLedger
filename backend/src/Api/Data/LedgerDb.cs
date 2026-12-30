using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Api.Data;

public sealed class LedgerDb(DbContextOptions<LedgerDb> options, IHttpContextAccessor http) : DbContext(options)
{
    Guid OwnerId => Guid.TryParse(http.HttpContext?.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id) ? id : Guid.Empty;
    public DbSet<User> Users => Set<User>();

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Record>())
        {
            if (entry.State == EntityState.Added) entry.Entity.OwnerId = OwnerId;
            if (OwnerId == Guid.Empty || entry.Entity.OwnerId != OwnerId || entry.Property(x => x.OwnerId).IsModified)
                throw new InvalidOperationException("Chủ sở hữu không hợp lệ.");
        }
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Credential> Credentials => Set<Credential>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("learnledger");
        var users = model.Entity<User>();
        users.ToTable("users").HasQueryFilter(x => x.DeletedAt == null);
        users.Property(x => x.Email).HasMaxLength(254);
        users.Property(x => x.DisplayName).HasMaxLength(100);
        users.HasIndex(x => x.Email).IsUnique();
        users.HasIndex(x => x.VerificationHash).IsUnique();
        users.HasIndex(x => x.ResetHash).IsUnique();
        foreach (var type in new[] { typeof(Customer), typeof(Credential), typeof(Order) })
        {
            model.Entity(type).HasOne(typeof(User)).WithMany().HasForeignKey(nameof(Record.OwnerId)).OnDelete(DeleteBehavior.Restrict);
            model.Entity(type).Property(nameof(Record.OwnerId)).IsConcurrencyToken();
        }
        model.Entity<Customer>().ToTable("customers").HasQueryFilter(x => x.DeletedAt == null && x.OwnerId == OwnerId);
        var credentials = model.Entity<Credential>();
        credentials.ToTable("credentials").HasQueryFilter(x => x.DeletedAt == null && x.OwnerId == OwnerId);
        credentials.HasOne<Customer>().WithMany().HasForeignKey(x => new { x.OwnerId, x.CustomerId }).HasPrincipalKey(x => new { x.OwnerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        var orders = model.Entity<Order>();
        orders.ToTable("orders", t =>
        {
            t.HasCheckConstraint("valid_status", "status IN ('chua-lam','dang-lam','xong','huy')");
            t.HasCheckConstraint("valid_costs", "price >= 0 AND tool_cost >= 0 AND other_cost >= 0");
            t.HasCheckConstraint("valid_payment", """
                (payment_status = 'chua-thu' AND paid_amount = 0) OR
                (payment_status = 'da-thu-du' AND paid_amount = price) OR
                (payment_status = 'da-coc' AND paid_amount > 0 AND paid_amount < price)
                """);
        }).HasQueryFilter(x => x.DeletedAt == null && x.OwnerId == OwnerId);
        orders.HasOne<Customer>().WithMany().HasForeignKey(x => new { x.OwnerId, x.CustomerId }).HasPrincipalKey(x => new { x.OwnerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        orders.HasOne<Credential>().WithMany().HasForeignKey(x => new { x.OwnerId, x.CredentialId }).HasPrincipalKey(x => new { x.OwnerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        orders.HasIndex(x => new { x.OwnerId, x.ReceivedDate });
        foreach (var entity in model.Model.GetEntityTypes())
        {
            entity.FindProperty(nameof(Record.DeletedAt))!.IsConcurrencyToken = true;
            foreach (var property in entity.GetProperties())
                property.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
        }
    }
}

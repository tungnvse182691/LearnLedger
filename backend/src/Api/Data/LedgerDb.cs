using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Api.Data;

public sealed class LedgerDb(DbContextOptions<LedgerDb> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Credential> Credentials => Set<Credential>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("learnledger");
        model.Entity<Customer>().ToTable("customers").HasQueryFilter(x => x.DeletedAt == null);
        var credentials = model.Entity<Credential>();
        credentials.ToTable("credentials").HasQueryFilter(x => x.DeletedAt == null);
        credentials.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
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
        }).HasQueryFilter(x => x.DeletedAt == null);
        orders.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        orders.HasOne<Credential>().WithMany().HasForeignKey(x => x.CredentialId).OnDelete(DeleteBehavior.Restrict);
        orders.HasIndex(x => x.ReceivedDate);
        foreach (var entity in model.Model.GetEntityTypes())
        {
            entity.FindProperty(nameof(Record.DeletedAt))!.IsConcurrencyToken = true;
            foreach (var property in entity.GetProperties())
                property.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
        }
    }
}

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace StockFlow;

public class Account : IdentityUser { public bool Active { get; set; } = true; public string DisplayName { get; set; } = ""; }
public class Session : Record
{
    public string UserId { get; set; } = "";
    public string Digest { get; set; } = "";
    public DateTime Expires { get; set; }
}
public class Database(DbContextOptions<Database> options) : IdentityDbContext<Account>(options)
{
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Session>().HasIndex(x => x.Digest).IsUnique();
        b.Entity<Session>().HasOne<Account>().WithMany().HasForeignKey(x => x.UserId);
        b.Entity<Audit>().HasIndex(x => x.CreatedAt);
        b.Entity<Movement>().HasIndex(x => new { x.ProductId, x.CreatedAt });
        b.Entity<Product>().HasIndex(x => x.Sku).IsUnique();
        b.Entity<Category>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Supplier>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Customer>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Product>().HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId);
        b.Entity<Product>().HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId);
        b.Entity<Order>().HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId);
        b.Entity<Order>().HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
        b.Entity<Order>().HasIndex(x => new { x.Status, x.CreatedAt });
        b.Entity<Line>().HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Line>().HasIndex(x => new { x.OrderId, x.ProductId }).IsUnique();
        foreach (var p in b.Model.GetEntityTypes().SelectMany(t => t.GetProperties()).Where(p => p.ClrType == typeof(decimal))) { p.SetPrecision(18); p.SetScale(2); }
    }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var e in ChangeTracker.Entries<Record>().Where(e => e.State == EntityState.Modified))
        {
            e.Entity.UpdatedAt = DateTime.UtcNow; e.Entity.Version = Guid.NewGuid();
        }
        return base.SaveChangesAsync(ct);
    }
}

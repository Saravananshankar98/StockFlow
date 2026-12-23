using StockFlow;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

internal static class ReportDates
{
    // Calendar dates sent by the UI represent midnight UTC.
    public static DateTime? Utc(DateTime? value) => value?.Kind == DateTimeKind.Unspecified
        ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
        : value?.ToUniversalTime();
}

[ApiController, Authorize, Route("api/v1")]
public class Insights(Database db, UserManager<Account> users) : ControllerBase
{
    [HttpGet("dashboard/summary"), HttpGet("dashboard/charts")]
    public async Task<object> Summary(CancellationToken ct, DateTime? from = null, DateTime? to = null, int? category = null)
    {
        var now = DateTime.UtcNow;
        var start = ReportDates.Utc(from) ?? new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-5);
        var end = ReportDates.Utc(to) ?? now;
        var products = await db.Set<Product>().Where(p => p.Active && (category == null || category == p.CategoryId)).Select(p => new { p.Id, p.Name, p.Stock, p.Reorder, p.Cost, p.CategoryId }).ToListAsync(ct);
        var categories = await db.Set<Category>().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        var orders = await db.Set<Order>().AsNoTracking().Include(o => o.Items).Where(o => o.CreatedAt >= start && o.CreatedAt < end && (category == null || o.Items.Any(i => db.Set<Product>().Any(p => p.Id == i.ProductId && p.CategoryId == category)))).OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
        var sales = orders.Where(o => o.Status == "Completed");
        var top = sales.SelectMany(o => o.Items).GroupBy(i => i.ProductId).Select(g => new { name = products.FirstOrDefault(p => p.Id == g.Key)?.Name ?? "Archived #" + g.Key, units = g.Sum(i => (long)i.Quantity) }).OrderByDescending(x => x.units).Take(8);
        return new
        {
            metrics = new { products = products.Count, stockValue = products.Sum(p => p.Cost * p.Stock), lowStock = products.Count(p => p.Stock <= p.Reorder), suppliers = await db.Set<Supplier>().CountAsync(x => x.Active, ct), monthlySales = sales.Where(o => o.CreatedAt.Year == now.Year && o.CreatedAt.Month == now.Month).Sum(o => o.Total), pending = orders.Count(o => o.Status == "Pending Approval"), completed = sales.Count() },
            trend = orders.GroupBy(o => o.CreatedAt.ToString("yyyy-MM")).OrderBy(g => g.Key).Select(g => new { name = g.Key, sales = g.Where(o => o.Status == "Completed").Sum(o => o.Total), purchases = g.Where(o => o.Status == "Received").Sum(o => o.Total) }),
            breakdown = products.GroupBy(x => x.CategoryId).Select(g => new { name = categories[g.Key], units = g.Sum(p => (long)p.Stock) }),
            statuses = orders.GroupBy(o => o.Status).Select(g => new { name = g.Key, orders = g.Count() }),
            suppliers = orders.Where(o => o.Status == "Received").GroupBy(o => o.SupplierId).Select(g => new { name = "Supplier " + g.Key, purchases = g.Sum(o => o.Total) }),
            top,
            alerts = products.Where(p => p.Stock <= p.Reorder).OrderBy(p => p.Stock).Take(6),
            recent = orders.Take(8).Select(o => new { o.Number, o.Total, o.Status }),
            movements = await db.Set<Movement>().OrderByDescending(m => m.CreatedAt).Take(6).Select(m => new { m.Product.Name, m.Quantity, m.Type }).ToListAsync(ct)
        };
    }
    [HttpGet("roles"), Authorize(Roles = "Admin")]
    public string[] Roles() => ["Admin", "Manager", "Staff"];
    [HttpGet("users"), Authorize(Roles = "Admin")]
    public async Task<object> Users(CancellationToken ct, string q = "")
    {
        var items = await (from u in db.Users join ur in db.UserRoles on u.Id equals ur.UserId join r in db.Roles on ur.RoleId equals r.Id where r.Name != "Viewer" && u.Email!.Contains(q) select new { u.Id, u.Email, u.DisplayName, u.Active, role = r.Name }).ToListAsync(ct);
        return new { items, total = items.Count };
    }
    public record Profile(string Email, string DisplayName, string Role, bool Active, string? Password);
    [HttpPost("users"), HttpPut("users/{id}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Save(Profile x, CancellationToken ct, string? id = null)
    {
        if (!Roles().Contains(x.Role) || string.IsNullOrWhiteSpace(x.DisplayName)) return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var u = id == null ? new Account { Email = x.Email, UserName = x.Email } : await users.FindByIdAsync(id) ?? throw new KeyNotFoundException();
        if (id == users.GetUserId(User) || id != null && await users.IsInRoleAsync(u, "Viewer")) return Forbid();
        u.DisplayName = x.DisplayName; u.Active = x.Active;
        void Check(IdentityResult r) { if (!r.Succeeded) throw new Rule(string.Join(" ", r.Errors.Select(e => e.Description))); }
        if (id == null) Check(await users.CreateAsync(u, x.Password ?? ""));
        else
        {
            Check(await users.RemoveFromRolesAsync(u, await users.GetRolesAsync(u)));
            Check(await users.UpdateSecurityStampAsync(u));
            db.RemoveRange(db.Set<Session>().Where(s => s.UserId == id));
        }
        Check(await users.AddToRoleAsync(u, x.Role));
        db.Add(new Audit { Actor = User.Identity!.Name!, Entity = "User", Reference = u.Id, Action = x.Role + " active=" + x.Active });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return Ok(new { u.Id });
    }
}

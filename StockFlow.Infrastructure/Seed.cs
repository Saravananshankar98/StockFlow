using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace StockFlow;

public static class Seed
{
    public static async Task Run(Database db, UserManager<Account> users, RoleManager<IdentityRole> roles, string? password)
    {
        foreach (var role in new[] { "Admin", "Manager", "Staff", "Viewer" })
        {
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new(role));
            if (password == null && role != "Viewer") continue;
            var email = role.ToLowerInvariant() + "@stockflow.demo";
            if (await users.FindByEmailAsync(email) != null) continue;
            var u = new Account { UserName = email, Email = email, DisplayName = role };
            var result = role == "Viewer" ? await users.CreateAsync(u) : await users.CreateAsync(u, password!);
            if (!result.Succeeded || !(await users.AddToRoleAsync(u, role)).Succeeded) throw new Exception("Account seed failed");
        }
        if (await db.Set<Product>().AnyAsync()) return;
        await using var tx = await db.Database.BeginTransactionAsync();
        var cats = "Audio,Computers,Displays,Storage,Networking,Accessories,Office,Power".Split(',').Select(n => new Category { Name = n }).ToArray();
        var suppliers = "Deccan,Coastal,Lotus,Malabar,Coral,Cedar,Indigo,Kaveri,Nilgiri,Summit".Split(',').Select((n, i) => new Supplier { Name = n + " Electronics", Code = "SUP" + i, Country = "India", City = i % 2 == 0 ? "Chennai" : "Pune", Email = n + "@example.org" }).ToArray();
        var customers = Enumerable.Range(0, 20).Select(i => new Customer { Name = suppliers[i % 10].Name.Split(' ')[0] + (i < 10 ? " Systems" : " Studio"), Code = "CU" + i, Email = $"orders{i}@example.org" }).ToArray();
        db.AddRange(cats); db.AddRange(suppliers); db.AddRange(customers); await db.SaveChangesAsync();
        var products = new List<Product>();
        for (int i = 0; i < 50; i++)
        {
            var name = "Wireless headset,Mini PC,IPS monitor,Portable SSD,Wi-Fi router,USB hub,Desk lamp,Power bank".Split(',')[i % 8];
            int price = 500 + i * 120;
            var p = new Product { Name = $"{name} X{100 + i}", Sku = $"SF-{1000 + i}", SupplierId = suppliers[i % 10].Id, CategoryId = cats[i % 8].Id, Reorder = 10, Price = price, Cost = price * 0.7m };
            db.Add(p); var m = p.Change(i % 6 == 0 ? 9 : 50 + i, "Opening Stock", p.Sku, "Initial balance", "Seed"); m.CreatedAt = DateTime.UtcNow.AddMonths(-6); db.Add(m); products.Add(p);
        }
        await db.SaveChangesAsync();
        foreach (int i in Enumerable.Range(0, 80).OrderByDescending(n => n * 13 % 171))
        {
            bool buy = i < 30; var p = products[(i * 7) % 50];
            var order = new Order { CreatedAt = DateTime.UtcNow.AddDays(-((i * 13) % 171)), SupplierId = buy ? p.SupplierId : null, CustomerId = buy ? null : customers[i % 20].Id, Items = [new() { ProductId = p.Id, Quantity = buy ? 14 : 1 + i % 4, Price = buy ? p.Cost : p.Price }] };
            db.Add(order); await db.SaveChangesAsync();
            string[] steps = buy ? ["submit", "approve", "receive"] : ["confirm", "complete"];
            foreach (var step in steps.Take(i % 10 < steps.Length ? i % 10 : steps.Length))
            {
                foreach (var m in Workflow.Apply(order, step, new() { { p.Id, p } }, "Seed")) { m.CreatedAt = order.CreatedAt; db.Add(m); }
            }
        }
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
}

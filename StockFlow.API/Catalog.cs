using StockFlow;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

[Authorize, ApiController, Route("api/v1")]
public class Catalog(Database db) : ControllerBase
{
    const string Managers = "Admin,Manager";
    string Actor => User.Identity!.Name!;
    [HttpGet("categories"), HttpGet("suppliers"), HttpGet("customers"), HttpGet("products"), HttpGet("inventory"), HttpGet("inventory/transactions"), HttpGet("purchase-orders"), HttpGet("sales-orders"), HttpGet("audit-logs"), HttpGet("reports/sales"), HttpGet("reports/purchases"), HttpGet("reports/inventory")]
    public async Task<IActionResult> List(CancellationToken ct, string q = "", int page = 1, int size = 20, int? category = null, int? supplier = null, string status = "", string sort = "", DateTime? from = null, DateTime? to = null, int? product = null, int? partner = null)
    {
        var path = Request.Path.Value!.Split('/').Last();
        if ((path == "audit-logs" && !User.IsInRole("Admin")) || (Request.Path.Value.Contains("reports/") && User.IsInRole("Staff"))) return Forbid();
        if (page < 1 || page > 100000 || size < 1 || size > 200) return BadRequest();
        async Task<IActionResult> Page<T>(IQueryable<T> query) where T : class
        {
            var total = await query.CountAsync(ct);
            var items = await query.AsNoTracking().Skip((page - 1) * size).Take(size).ToListAsync(ct);
            return Ok(new { total, page, size, items });
        }
        bool? active = status == "Active" ? true : status == "Inactive" ? false : null;
        var products = db.Set<Product>().Where(p => (category == null || p.CategoryId == category) && (supplier == null || p.SupplierId == supplier));
        switch (path)
        {
            case "categories": return await Page(db.Set<Category>().Where(x => x.Name.Contains(q) && (active == null || active == x.Active)).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.Active, x.Description, x.Version, products = products.Count(p => p.CategoryId == x.Id) }));
            case "suppliers": return await Page(db.Set<Supplier>().Where(x => (x.Name.Contains(q) || x.Code.Contains(q)) && (active == null || active == x.Active)).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.Code, x.Active, x.Email, x.Phone, x.Address, x.City, x.State, x.Country, x.TaxNumber, x.ContactPerson, x.Version }));
            case "customers": return await Page(db.Set<Customer>().Where(x => (x.Name.Contains(q) || x.Code.Contains(q)) && (active == null || active == x.Active)).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.Code, x.Active, x.Email, x.Phone, x.Address, x.ShippingAddress, x.Version }));
            case "transactions": return await Page(db.Set<Movement>().Where(m => (product == null || m.ProductId == product) && (m.Product.Name.Contains(q) || m.Reference.Contains(q)) && (status == "" || status == m.Type)).OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.Product.Name, x.Type, x.Quantity, x.Previous, x.Current, x.Reference, x.Reason, x.Actor, x.CreatedAt, x.ProductId }));
            case "audit-logs": return await Page(db.Set<Audit>().Where(x => x.Actor.Contains(q) || x.Action.Contains(q)).OrderByDescending(x => x.Id).Select(x => new { x.Id, x.Action, x.Entity, x.Reference, x.Actor, x.CreatedAt }));
            case "inventory":
            case "products":
                products = products.Where(p => (p.Name.Contains(q) || p.Sku.Contains(q)) && (active == null || p.Active == active) && (status != "Low" || p.Stock <= p.Reorder) && (status != "Out" || p.Stock == 0));
                products = sort switch { "sku" => products.OrderBy(p => p.Sku), "stock" => products.OrderBy(p => p.Stock).ThenBy(p => p.Id), "name" => products.OrderBy(p => p.Name).ThenBy(p => p.Id), _ => products.OrderByDescending(p => p.Id) };
                return await Page(products.Select(p => new { p.Id, p.Name, p.Sku, p.Stock, p.Price, p.Cost, p.Reorder, p.Unit, p.Active, p.Description, p.CategoryId, p.SupplierId, p.CreatedAt, p.UpdatedAt, p.Version, value = p.Stock * p.Cost }));
            default:
                bool buy = path.StartsWith("purchase");
                var digits = q.Trim().ToUpper().Replace("PO", "").Replace("SO", "").TrimStart('0');
                from = ReportDates.Utc(from);
                to = ReportDates.Utc(to);
                var orders = db.Set<Order>().Where(x => (x.SupplierId != null) == buy && (partner == null || (x.SupplierId ?? x.CustomerId) == partner) && (status == "" || x.Status == status) && (q == "" || x.Id.ToString().Contains(digits) || x.Notes.Contains(q)) && (from == null || x.CreatedAt >= from) && (to == null || x.CreatedAt < to) && (category == null || x.Items.Any(i => products.Any(p => p.Id == i.ProductId))));
                return await Page(orders.OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.Number, x.Status, x.Total, partnerId = x.SupplierId ?? x.CustomerId, x.CreatedAt, x.Expected, x.Notes, x.Tax, x.Discount, x.Payment, x.Version, items = x.Items.Select(i => new Item(i.ProductId, i.Quantity, i.Price)).ToList() }));
        }
    }
    [Authorize(Roles = Managers), HttpPost("products"), HttpPost("categories"), HttpPost("suppliers"), HttpPost("customers"), HttpPut("products/{id:int}"), HttpPut("categories/{id:int}"), HttpPut("suppliers/{id:int}"), HttpPut("customers/{id:int}"), HttpDelete("products/{id:int}"), HttpDelete("categories/{id:int}"), HttpDelete("suppliers/{id:int}"), HttpDelete("customers/{id:int}")]
    public async Task<IActionResult> Save(Entry? input, CancellationToken ct, int id = 0)
    {
        var kind = Request.Path.Value!.Split('/')[3];
        Named entity = kind switch
        {
            "products" => id == 0 ? new Product() : await Find<Product>(id, ct),
            "categories" => id == 0 ? new Category() : await Find<Category>(id, ct),
            "customers" => id == 0 ? new Customer() : await Find<Customer>(id, ct),
            _ => id == 0 ? new Supplier() : await Find<Supplier>(id, ct)
        };
        if (HttpMethods.IsDelete(Request.Method)) entity.Active = false;
        else
        {
            var x = input ?? throw new Rule("Missing data");
            if (string.IsNullOrWhiteSpace(x.Name) || x.Name.Length > 150) throw new Rule("Name required, maximum 150 characters");
            if (id != 0 && entity.Version != x.Version) return Conflict();
            entity.Name = x.Name.Trim(); entity.Active = x.Active; entity.Description = x.Description;
            if (entity is Contact c)
            {
                if (string.IsNullOrWhiteSpace(x.Code) || x.Code.Length > 60 || !System.Net.Mail.MailAddress.TryCreate(x.Email, out _)) throw new Rule("Provide a code and valid email");
                c.Code = x.Code.Trim(); c.Email = x.Email; c.Phone = x.Phone; c.Address = x.Address;
                if (c is Customer customer) customer.ShippingAddress = x.ShippingAddress;
                if (c is Supplier s) { s.City = x.City; s.State = x.State; s.Country = x.Country; s.ContactPerson = x.ContactPerson; s.TaxNumber = x.TaxNumber; }
            }
            if (entity is Product p)
            {
                var validation = new ProductValidator().Validate(x);
                if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
                if (id != 0 && x.Stock != p.Stock) throw new Rule("Use a stock adjustment");
                p.Sku = x.Sku.Trim().ToUpperInvariant(); p.Unit = x.Unit; p.Price = x.Price; p.Cost = x.Cost; p.Reorder = x.Reorder; p.SupplierId = x.SupplierId; p.CategoryId = x.CategoryId;
                if (p.Active && (!await db.Set<Category>().AnyAsync(a => a.Id == p.CategoryId && a.Active, ct) || !await db.Set<Supplier>().AnyAsync(a => a.Id == p.SupplierId && a.Active, ct))) throw new Rule("Select active category and supplier");
                if (id == 0) db.Add(p.Change(x.Stock, "Opening Stock", p.Sku, "Created", Actor));
            }
        }
        if (entity is Category && !entity.Active && await db.Set<Product>().AnyAsync(p => p.CategoryId == id && p.Active, ct)) throw new Rule("Category has active products");
        if (id == 0) db.Add(entity);
        return await Commit(entity, kind, Request.Method, ct);
    }
    async Task<T> Find<T>(int id, CancellationToken ct) where T : Record => await db.Set<T>().FindAsync([id], ct) ?? throw new KeyNotFoundException();
    async Task<IActionResult> Commit(Record entity, string kind, string action, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.SaveChangesAsync(ct);
        db.Add(new Audit { Actor = Actor, Entity = kind, Action = action, Reference = entity.Id.ToString() });
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        return Ok(new { entity.Id, entity.Version });
    }
    [Authorize(Roles = Managers), HttpPost("inventory/adjustments")]
    public async Task<IActionResult> Adjust(Adjustment input, CancellationToken ct)
    {
        if (input.Quantity == 0 || string.IsNullOrWhiteSpace(input.Reason)) throw new Rule("Enter a signed quantity and reason");
        var p = await Find<Product>(input.ProductId, ct);
        db.Add(p.Change(input.Quantity, input.Quantity > 0 ? "Adjustment In" : "Adjustment Out", Guid.NewGuid().ToString(), input.Reason, Actor));
        return await Commit(p, "inventory", "adjust", ct);
    }
    [Authorize(Roles = "Staff,Admin,Manager"), HttpPost("purchase-orders"), HttpPost("sales-orders"), HttpPut("purchase-orders/{id:int}"), HttpPut("sales-orders/{id:int}")]
    public async Task<IActionResult> DraftOrder(Draft x, CancellationToken ct, int id = 0)
    {
        var kind = Request.Path.Value!.Split('/')[3];
        bool buy = kind == "purchase-orders";
        var order = id == 0 ? new Order() : await db.Set<Order>().Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == id && (o.SupplierId != null) == buy, ct) ?? throw new KeyNotFoundException();
        if (id != 0 && (order.Status != "Draft" || order.Version != x.Version || User.IsInRole("Staff"))) return Forbid();
        if (x.Items.Length is < 1 or > 100 || x.Items.Select(i => i.ProductId).Distinct().Count() != x.Items.Length) throw new Rule("Choose 1–100 distinct products");
        if (buy ? !await db.Set<Supplier>().AnyAsync(s => s.Id == x.PartnerId && s.Active, ct) : !await db.Set<Customer>().AnyAsync(s => s.Id == x.PartnerId && s.Active, ct)) throw new Rule("Invalid partner");
        order.SupplierId = buy ? x.PartnerId : null; order.CustomerId = buy ? null : x.PartnerId;
        order.Expected = x.Expected; order.Payment = x.Payment; order.Notes = x.Notes; order.Tax = x.Tax; order.Discount = x.Discount;
        var ids = x.Items.Select(i => i.ProductId).ToArray();
        var map = await db.Set<Product>().Where(p => ids.Contains(p.Id) && p.Active).ToDictionaryAsync(p => p.Id, ct);
        order.Items.Clear();
        foreach (var i in x.Items)
        {
            if (!map.TryGetValue(i.ProductId, out var p) || i.Quantity <= 0 || i.Price < 0 || buy && p.SupplierId != x.PartnerId) throw new Rule("Invalid product, supplier, quantity or price");
            order.Items.Add(new() { ProductId = p.Id, Quantity = i.Quantity, Price = i.Price ?? (buy ? p.Cost : p.Price) });
        }
        if (order.Total < 0 || x.Tax < 0 || x.Discount < 0 || order.Items.Select(l => l.Price).Append(x.Tax).Append(x.Discount).Any(v => v != decimal.Round(v, 2) || v > 9999999999999999m)) throw new Rule("Check amounts and decimal places");
        if (id == 0) db.Add(order); else db.Entry(order).Property(o => o.Version).IsModified = true;
        return await Commit(order, kind, "draft", ct);
    }
    [Authorize(Roles = Managers), HttpPost("purchase-orders/{id:int}/{step}"), HttpPost("sales-orders/{id:int}/{step}")]
    public async Task<IActionResult> Transition(int id, string step, CancellationToken ct)
    {
        var kind = Request.Path.Value!.Split('/')[3];
        bool buy = kind == "purchase-orders";
        var order = await db.Set<Order>().Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == id && (o.SupplierId != null) == buy, ct) ?? throw new KeyNotFoundException();
        var ids = order.Items.Select(i => i.ProductId).ToArray();
        var products = await db.Set<Product>().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        if (step == "confirm" && products.Values.Any(p => !p.Active)) throw new Rule("Inactive product");
        db.AddRange(Workflow.Apply(order, step, products, Actor));
        return await Commit(order, kind, step, ct);
    }
}

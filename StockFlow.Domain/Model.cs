using System.ComponentModel.DataAnnotations;
namespace StockFlow;

public abstract class Record
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    [ConcurrencyCheck] public Guid Version { get; set; } = Guid.NewGuid();
}
public abstract class Named : Record
{
    [MaxLength(150)] public string Name { get; set; } = "";
    public bool Active { get; set; } = true;
    public string Description { get; set; } = "";
}
public class Category : Named { }
public abstract class Contact : Named
{
    [MaxLength(60)] public string Code { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
}
public class Supplier : Contact
{
    public string ContactPerson { get; set; } = "";
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public string Country { get; set; } = "";
    public string TaxNumber { get; set; } = "";
}
public class Customer : Contact { public string ShippingAddress { get; set; } = ""; }
public class Product : Named
{
    [MaxLength(60)] public string Sku { get; set; } = "";
    public int CategoryId { get; set; }
    public int SupplierId { get; set; }
    public decimal Cost { get; set; }
    public decimal Price { get; set; }
    public string Unit { get; set; } = "pcs";
    public int Reorder { get; set; }
    public int Stock { get; private set; }
    public Movement Change(int delta, string type, string reference, string reason, string actor)
    {
        var before = Stock;
        var after = checked(before + delta);
        if (after < 0) throw new Rule($"Insufficient stock for {Sku}. Available {before}.");
        Stock = after;
        return new() { Product = this, Quantity = delta, Previous = before, Current = after, Type = type, Reference = reference, Reason = reason, Actor = actor };
    }
}
public class Rule(string message) : Exception(message);
public class Movement : Record
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
    public int Previous { get; set; }
    public int Current { get; set; }
    public string Type { get; set; } = "";
    public string Reference { get; set; } = "";
    public string Reason { get; set; } = "";
    public string Actor { get; set; } = "";
}
public class Audit : Record
{
    public string Actor { get; set; } = "";
    public string Action { get; set; } = "";
    public string Entity { get; set; } = "";
    public string Reference { get; set; } = "";
}
public class Line
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
}
public class Order : Record
{
    public int? SupplierId { get; set; }
    public int? CustomerId { get; set; }
    public DateTime? Expected { get; set; }
    public string Notes { get; set; } = "";
    public string Payment { get; set; } = "Unpaid";
    public string Status { get; private set; } = "Draft";
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public List<Line> Items { get; set; } = [];
    public decimal Total => Items.Sum(x => x.Quantity * x.Price) + Tax - Discount;
    public string Number => (SupplierId != null ? "PO" : "SO") + Id.ToString("D5");
    public int Transition(string action)
    {
        var (next, sign) = (SupplierId != null, Status, action) switch
        {
            (true, "Draft", "submit") => ("Pending Approval", 0),
            (true, "Pending Approval", "approve") => ("Approved", 0),
            (true, "Approved", "receive") => ("Received", 1),
            (false, "Draft", "confirm") => ("Confirmed", -1),
            (false, "Confirmed", "complete") => ("Completed", 0),
            (false, "Confirmed", "cancel") => ("Cancelled", 1),
            (_, "Draft" or "Pending Approval" or "Approved", "cancel") => ("Cancelled", 0),
            _ => throw new Rule("Invalid order transition.")
        };
        Status = next; return sign;
    }
}

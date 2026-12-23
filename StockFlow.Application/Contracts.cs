using FluentValidation;
namespace StockFlow;

public record Entry(string Name, bool Active = true, string Description = "", string Code = "", string Email = "", string Phone = "", string Address = "", string City = "", string State = "", string Country = "", string TaxNumber = "", string ContactPerson = "", string ShippingAddress = "", string Sku = "", int CategoryId = 0, int SupplierId = 0, decimal Cost = 0, decimal Price = 0, int Stock = 0, int Reorder = 0, string Unit = "pcs", Guid? Version = null);
public class ProductValidator : AbstractValidator<Entry>
{
    public ProductValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0).PrecisionScale(16, 2, true);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0).PrecisionScale(16, 2, true);
        RuleFor(x => x.Stock).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Reorder).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Unit).NotEmpty();
    }
}
public record Item(int ProductId, int Quantity, decimal? Price);
public record Draft(int PartnerId, Item[] Items, decimal Tax = 0, decimal Discount = 0, string Notes = "", DateTime? Expected = null, string Payment = "Unpaid", Guid? Version = null);
public record Adjustment(int ProductId, int Quantity, string Reason);
public static class Workflow
{
    public static IEnumerable<Movement> Apply(Order order, string action, Dictionary<int, Product> products, string actor)
    {
        int sign = order.Transition(action);
        if (sign == 0) return [];
        return order.Items.Select(i => products[i.ProductId].Change(sign * i.Quantity, action switch { "receive" => "Purchase Receipt", "confirm" => "Sales Issue", _ => "Sales Cancellation" }, order.Number, action, actor)).ToList();
    }
}

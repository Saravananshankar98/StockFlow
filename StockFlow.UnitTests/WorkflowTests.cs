using Xunit;
using StockFlow;

public class WorkflowTests
{
    [Fact]
    public void ProductValidation()
    {
        var validator = new ProductValidator();
        Assert.False(validator.Validate(new Entry("", Price: -1, Stock: -1)).IsValid);
        Assert.True(validator.Validate(new Entry("Monitor", Sku: "MON")).IsValid);
    }
    static Order Create(bool purchase) => new() { SupplierId = purchase ? 1 : null, CustomerId = purchase ? null : 1, Items = [new() { ProductId = 1, Quantity = 4, Price = 20 }] };
    readonly Dictionary<int, Product> catalog = new() { { 1, new Product() } };
    [Fact]
    public void ReceiveExactlyOnce()
    {
        var o = Create(true);
        Assert.Throws<Rule>(() => o.Transition("receive"));
        foreach (var step in new[] { "submit", "approve" }) Assert.Empty(Workflow.Apply(o, step, catalog, "test"));
        Assert.Single(Workflow.Apply(o, "receive", catalog, "test"));
        Assert.Throws<Rule>(() => Workflow.Apply(o, "receive", catalog, "test"));
        Assert.Equal(4, catalog[1].Stock);
    }
    [Fact]
    public void IssueThenRestore()
    {
        var o = Create(false);
        catalog[1].Change(5, "Opening", "", "", "test");
        Workflow.Apply(o, "confirm", catalog, "test");
        Assert.Equal(1, catalog[1].Stock);
        Assert.Throws<Rule>(() => Workflow.Apply(o, "confirm", catalog, "test"));
        Workflow.Apply(o, "cancel", catalog, "test");
        Assert.Equal(5, catalog[1].Stock);
    }
    [Fact]
    public void RejectInsufficient()
    {
        Assert.Throws<Rule>(() => Workflow.Apply(Create(false), "confirm", catalog, "test"));
        Assert.Equal(0, catalog[1].Stock);
    }
}

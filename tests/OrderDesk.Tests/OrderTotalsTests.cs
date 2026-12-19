using OrderDesk.Core.Orders;

namespace OrderDesk.Tests;

public class OrderTotalsTests
{
    private static OrderLine Line(int quantity, decimal unitPrice) =>
        new() { Quantity = quantity, UnitPrice = unitPrice };

    [Fact]
    public void Subtotal_is_the_sum_of_every_line()
    {
        var lines = new[] { Line(2, 10.00m), Line(1, 25.50m) };

        var total = OrderTotals.CalculateTotal(lines, 0m, "OR");

        Assert.Equal(45.50m, total.Subtotal);
        Assert.Equal(0m, total.QuantityDiscount);
        Assert.Equal(55.45m, total.Total); // 45.50 + 9.95 shipping
    }

    [Theory]
    [InlineData("OH", 11.50)]
    [InlineData("TX", 12.50)]
    [InlineData("OR", 0.00)]
    public void Tax_uses_the_ship_to_state_rate(string state, double expectedTax)
    {
        var total = OrderTotals.CalculateTotal(new[] { Line(1, 200.00m) }, 0m, state);

        Assert.Equal((decimal)expectedTax, total.Tax);
        Assert.Equal(200.00m + (decimal)expectedTax, total.Total);
    }

    [Fact]
    public void Twelve_units_get_the_five_percent_quantity_discount()
    {
        var total = OrderTotals.CalculateTotal(new[] { Line(12, 10.00m) }, 0m, "OR");

        Assert.Equal(6.00m, total.QuantityDiscount);
        Assert.Equal(114.00m, total.Total);
    }

    [Fact]
    public void Thirty_units_get_the_ten_percent_quantity_discount()
    {
        var total = OrderTotals.CalculateTotal(new[] { Line(30, 5.00m) }, 0m, "OR");

        Assert.Equal(15.00m, total.QuantityDiscount);
        Assert.Equal(135.00m, total.Total);
    }

    [Fact]
    public void Customer_discount_uses_the_negotiated_rate()
    {
        var total = OrderTotals.CalculateTotal(new[] { Line(2, 60.00m) }, 0.10m, "OR");

        Assert.Equal(12.00m, total.CustomerDiscount);
        Assert.Equal(108.00m, total.Total);
    }

    [Fact]
    public void Small_orders_pay_flat_shipping()
    {
        var total = OrderTotals.CalculateTotal(new[] { Line(1, 40.00m) }, 0m, "OR");

        Assert.Equal(OrderTotals.FlatShipping, total.Shipping);
        Assert.Equal(49.95m, total.Total);
    }

    [Fact]
    public void Large_orders_ship_free()
    {
        var total = OrderTotals.CalculateTotal(new[] { Line(1, 150.00m) }, 0m, "OR");

        Assert.Equal(0m, total.Shipping);
        Assert.Equal(150.00m, total.Total);
    }
}

using OrderDesk.Core.Customers;
using OrderDesk.Core.Orders;
using OrderDesk.Core.Reports;

namespace OrderDesk.Tests;

public class SalesReportsTests
{
    private static readonly Customer Acme = new(1, "Acme", "buyer@acme.example", "OH", 0m);

    private static OrderSummary Summary(int id, string date, OrderStatus status, decimal total) =>
        new(
            new Order { Id = id, CustomerId = Acme.Id, OrderDate = DateOnly.Parse(date), Status = status },
            Acme,
            new OrderTotal(total, 0m, 0m, 0m, 0m, total));

    [Fact]
    public void Daily_sales_groups_by_date_and_skips_cancelled_orders()
    {
        var orders = new[]
        {
            Summary(1, "2026-12-01", OrderStatus.Shipped, 100m),
            Summary(2, "2026-12-01", OrderStatus.Open, 50m),
            Summary(3, "2026-12-01", OrderStatus.Cancelled, 999m),
            Summary(4, "2026-12-02", OrderStatus.Shipped, 20m),
        };

        var rows = SalesReports.DailySales(orders);

        Assert.Equal(2, rows.Count);
        Assert.Equal(new DateOnly(2026, 12, 1), rows[0].Date);
        Assert.Equal(2, rows[0].Orders);
        Assert.Equal(150m, rows[0].Total);
        Assert.Equal(20m, rows[1].Total);
    }
}

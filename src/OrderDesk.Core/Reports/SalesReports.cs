using OrderDesk.Core.Orders;

namespace OrderDesk.Core.Reports;

public record DailySalesRow(DateOnly Date, int Orders, decimal Discounts, decimal Tax, decimal Total);

public record TopCustomerRow(string Customer, string State, int Orders, decimal Total);

/// <summary>Sales reports. Cancelled orders are left out of every report.</summary>
public static class SalesReports
{
    public static IReadOnlyList<DailySalesRow> DailySales(IEnumerable<OrderSummary> orders) =>
        Billable(orders)
            .GroupBy(o => o.Order.OrderDate)
            .OrderBy(g => g.Key)
            .Select(g => new DailySalesRow(
                g.Key,
                g.Count(),
                g.Sum(o => o.Total.QuantityDiscount + o.Total.CustomerDiscount),
                g.Sum(o => o.Total.Tax),
                g.Sum(o => o.Total.Total)))
            .ToList();

    public static IReadOnlyList<TopCustomerRow> TopCustomers(IEnumerable<OrderSummary> orders, int count = 5) =>
        Billable(orders)
            .GroupBy(o => o.Customer)
            .Select(g => new TopCustomerRow(g.Key.Name, g.Key.State, g.Count(), g.Sum(o => o.Total.Total)))
            .OrderByDescending(r => r.Total)
            .Take(count)
            .ToList();

    private static IEnumerable<OrderSummary> Billable(IEnumerable<OrderSummary> orders) =>
        orders.Where(o => o.Order.Status != OrderStatus.Cancelled);
}

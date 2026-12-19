using OrderDesk.Core.Customers;

namespace OrderDesk.Core.Orders;

/// <summary>An order together with its customer and calculated total.</summary>
public record OrderSummary(Order Order, Customer Customer, OrderTotal Total);

public class OrderService
{
    private readonly IOrderRepository _orders;
    private readonly ICustomerRepository _customers;

    public OrderService(IOrderRepository orders, ICustomerRepository customers)
    {
        _orders = orders;
        _customers = customers;
    }

    public IReadOnlyList<OrderSummary> GetOrderSummaries()
    {
        var customers = _customers.GetAll().ToDictionary(c => c.Id);
        return _orders.GetAll()
            .Select(o => Summarize(o, customers[o.CustomerId]))
            .ToList();
    }

    public OrderSummary? GetOrderSummary(int orderId)
    {
        var order = _orders.GetById(orderId);
        if (order is null) return null;

        var customer = _customers.GetById(order.CustomerId)
            ?? throw new InvalidOperationException($"Order {orderId} has no customer {order.CustomerId}.");
        return Summarize(order, customer);
    }

    /// <summary>Creates an open order dated today, priced at current product prices.</summary>
    public OrderSummary PlaceOrder(int customerId, IReadOnlyList<(int ProductId, int Quantity)> items)
    {
        var customer = _customers.GetById(customerId)
            ?? throw new ArgumentException($"Customer {customerId} does not exist.");
        if (items.Count == 0)
            throw new ArgumentException("An order needs at least one product.");

        var order = new Order
        {
            CustomerId = customerId,
            OrderDate = DateOnly.FromDateTime(DateTime.Today),
        };
        foreach (var (productId, quantity) in items)
        {
            if (quantity <= 0)
                throw new ArgumentException($"Quantity for product {productId} must be at least 1.");
            var product = _orders.FindProduct(productId)
                ?? throw new ArgumentException($"Product {productId} does not exist.");

            order.Lines.Add(new OrderLine
            {
                LineNo = order.Lines.Count + 1,
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = quantity,
                UnitPrice = product.UnitPrice,
            });
        }

        order.Id = _orders.Add(order);
        return Summarize(order, customer);
    }

    private static OrderSummary Summarize(Order order, Customer customer) =>
        new(order, customer, OrderTotals.CalculateTotal(order.Lines, customer.DiscountRate, customer.State));
}

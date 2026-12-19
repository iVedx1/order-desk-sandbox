namespace OrderDesk.Core.Orders;

/// <summary>Storage for orders. OrderDesk.Data implements this with SQLite.</summary>
public interface IOrderRepository
{
    IReadOnlyList<Order> GetAll();
    Order? GetById(int orderId);
    Product? FindProduct(int productId);

    /// <summary>Saves a new order with its lines and returns the new order id.</summary>
    int Add(Order order);
}

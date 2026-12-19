namespace OrderDesk.Core.Orders;

public enum OrderStatus { Open, Shipped, Cancelled }

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public DateOnly OrderDate { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Open;
    public List<OrderLine> Lines { get; } = new();
}

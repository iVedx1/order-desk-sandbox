namespace OrderDesk.Core.Orders;

public class OrderLine
{
    public int LineNo { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }

    /// <summary>The product's price when the order was placed.</summary>
    public decimal UnitPrice { get; set; }

    public decimal LineSubtotal => Quantity * UnitPrice;
}

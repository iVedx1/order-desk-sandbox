namespace OrderDesk.Core.Orders;

/// <summary>The charges that make up an order's total, each rounded to cents.</summary>
public record OrderTotal(
    decimal Subtotal,
    decimal QuantityDiscount,
    decimal CustomerDiscount,
    decimal Tax,
    decimal Shipping,
    decimal Total);

public static class OrderTotals
{
    public const decimal FlatShipping = 9.95m;
    public const decimal FreeShippingThreshold = 100.00m;

    // Sales tax by ship-to state. States not listed charge no sales tax.
    private static readonly Dictionary<string, decimal> TaxRates = new()
    {
        ["CA"] = 0.0725m,
        ["IL"] = 0.0625m,
        ["IN"] = 0.07m,
        ["KY"] = 0.06m,
        ["MI"] = 0.06m,
        ["NY"] = 0.04m,
        ["OH"] = 0.0575m,
        ["PA"] = 0.06m,
        ["TX"] = 0.0625m,
    };

    /// <summary>
    /// Calculates the total for an order. The pricing rules, in order:
    /// 1. Subtotal: the sum of quantity x unit price over all lines.
    /// 2. Quantity discount on the subtotal, by total units: 10 to 24 units 5%, 25 or more 10%.
    /// 3. Customer discount: the customer's negotiated rate, on the amount after step 2.
    /// 4. Sales tax for the ship-to state, on the amount after both discounts.
    /// 5. Shipping: a flat $9.95, free when the discounted amount is $100.00 or more.
    /// Every amount is rounded to cents, with halves rounded away from zero.
    /// </summary>
    public static OrderTotal CalculateTotal(
        IReadOnlyCollection<OrderLine> lines, decimal customerDiscountRate, string shipToState)
    {
        if (lines.Count == 0)
            throw new ArgumentException("An order needs at least one line.", nameof(lines));

        decimal subtotal = Money(lines.Sum(l => l.LineSubtotal));
        int units = lines.Sum(l => l.Quantity);
        decimal quantityDiscount = Money(subtotal * QuantityDiscountRate(units));
        decimal afterQuantityDiscount = subtotal - quantityDiscount;

        decimal tax = Money(afterQuantityDiscount * TaxRate(shipToState));
        decimal customerDiscount = Money(afterQuantityDiscount * customerDiscountRate);
        decimal discounted = afterQuantityDiscount - customerDiscount;

        decimal shipping = discounted >= FreeShippingThreshold ? 0m : FlatShipping;
        decimal total = discounted + tax + shipping;

        return new OrderTotal(subtotal, quantityDiscount, customerDiscount, tax, shipping, total);
    }

    public static decimal QuantityDiscountRate(int units) => units switch
    {
        >= 25 => 0.10m,
        >= 10 => 0.05m,
        _ => 0m,
    };

    public static decimal TaxRate(string state) =>
        TaxRates.GetValueOrDefault(state.ToUpperInvariant(), 0m);

    private static decimal Money(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);
}

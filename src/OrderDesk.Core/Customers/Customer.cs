namespace OrderDesk.Core.Customers;

/// <param name="State">Two-letter US state code; orders ship here and are taxed here.</param>
/// <param name="DiscountRate">Negotiated discount as a fraction: 0.05 means 5%.</param>
public record Customer(int Id, string Name, string Email, string State, decimal DiscountRate);

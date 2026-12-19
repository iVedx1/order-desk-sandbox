using System.Globalization;
using OrderDesk.Core.Orders;
using OrderDesk.Core.Reports;
using OrderDesk.Data;

namespace OrderDesk.Cli;

internal static class Program
{
    private const string Usage = """
        Usage: dotnet run --project src/OrderDesk.Cli -- <command>

        Commands:
          list-orders                              List every order with its total
          show-order <id>                          Show one order line by line
          add-order <customerId> <productId>:<qty> [<productId>:<qty> ...]
                                                   Place an order, for example: add-order 3 6:2 11:4
          report daily-sales                       Orders, discounts, tax and totals per day
          report top-customers                     The five customers with the highest totals
        """;

    private static int Main(string[] args)
    {
        // Format money and dates the same way on every machine.
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

        // The database lives in data/ under the folder you run the app from.
        var dbPath = Path.Combine("data", "orderdesk.db");
        var database = new Database(dbPath);
        if (database.EnsureCreated())
            Console.WriteLine($"Created {Path.GetFullPath(dbPath)} with sample data.{Environment.NewLine}");

        var orders = new OrderService(new SqliteOrderRepository(database), new SqliteCustomerRepository(database));

        try
        {
            return args switch
            {
                ["list-orders"] => ListOrders(orders),
                ["show-order", var id] => ShowOrder(orders, ParseNumber(id, "order id")),
                ["add-order", var customerId, .. var items] when items.Length > 0 =>
                    AddOrder(orders, ParseNumber(customerId, "customer id"), items),
                ["report", "daily-sales"] => DailySales(orders),
                ["report", "top-customers"] => TopCustomers(orders),
                _ => ShowUsage(),
            };
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static int ListOrders(OrderService orders)
    {
        Console.WriteLine($"{"Id",4}  {"Date",-10}  {"Customer",-30}  {"State",-5}  {"Status",-9}  {"Total",10}");
        foreach (var o in orders.GetOrderSummaries())
        {
            Console.WriteLine(
                $"{o.Order.Id,4}  {o.Order.OrderDate:yyyy-MM-dd}  {o.Customer.Name,-30}  " +
                $"{o.Customer.State,-5}  {o.Order.Status,-9}  {o.Total.Total,10:C}");
        }
        return 0;
    }

    private static int ShowOrder(OrderService orders, int orderId)
    {
        var summary = orders.GetOrderSummary(orderId);
        if (summary is null)
        {
            Console.Error.WriteLine($"Order {orderId} not found.");
            return 1;
        }

        var (order, customer, total) = summary;
        Console.WriteLine($"Order {order.Id}   {order.OrderDate:yyyy-MM-dd}   {order.Status}");
        Console.WriteLine($"Customer: {customer.Name} ({customer.State}), discount {customer.DiscountRate:P0}");
        Console.WriteLine();
        Console.WriteLine($"{"Line",4}  {"Product",-40}  {"Qty",4}  {"Unit price",10}  {"Amount",10}");
        foreach (var line in order.Lines)
        {
            Console.WriteLine(
                $"{line.LineNo,4}  {line.ProductName,-40}  {line.Quantity,4}  " +
                $"{line.UnitPrice,10:C}  {line.LineSubtotal,10:C}");
        }

        Console.WriteLine();
        PrintAmount("Subtotal", total.Subtotal);
        PrintAmount("Quantity discount", -total.QuantityDiscount);
        PrintAmount("Customer discount", -total.CustomerDiscount);
        PrintAmount("Sales tax", total.Tax);
        PrintAmount("Shipping", total.Shipping);
        PrintAmount("Total", total.Total);
        return 0;
    }

    private static int AddOrder(OrderService orders, int customerId, string[] items)
    {
        var parsed = items.Select(ParseItem).ToList();
        var summary = orders.PlaceOrder(customerId, parsed);
        Console.WriteLine($"Placed order {summary.Order.Id} for {summary.Customer.Name}.");
        Console.WriteLine();
        return ShowOrder(orders, summary.Order.Id);
    }

    private static int DailySales(OrderService orders)
    {
        var rows = SalesReports.DailySales(orders.GetOrderSummaries());
        Console.WriteLine($"{"Date",-10}  {"Orders",6}  {"Discounts",10}  {"Tax",10}  {"Total",11}");
        foreach (var r in rows)
            Console.WriteLine($"{r.Date:yyyy-MM-dd}  {r.Orders,6}  {r.Discounts,10:C}  {r.Tax,10:C}  {r.Total,11:C}");

        Console.WriteLine(
            $"{"All days",-10}  {rows.Sum(r => r.Orders),6}  {rows.Sum(r => r.Discounts),10:C}  " +
            $"{rows.Sum(r => r.Tax),10:C}  {rows.Sum(r => r.Total),11:C}");
        return 0;
    }

    private static int TopCustomers(OrderService orders)
    {
        var rows = SalesReports.TopCustomers(orders.GetOrderSummaries());
        Console.WriteLine($"{"#",2}  {"Customer",-30}  {"State",-5}  {"Orders",6}  {"Total",11}");
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            Console.WriteLine($"{i + 1,2}  {r.Customer,-30}  {r.State,-5}  {r.Orders,6}  {r.Total,11:C}");
        }
        return 0;
    }

    private static int ShowUsage()
    {
        Console.WriteLine(Usage);
        return 1;
    }

    private static void PrintAmount(string label, decimal amount)
    {
        // Write the minus sign ourselves; Windows and macOS format negative currency differently.
        string text = amount < 0 ? "-" + (-amount).ToString("C") : amount.ToString("C");
        Console.WriteLine($"{label,64}  {text,10}");
    }

    private static (int ProductId, int Quantity) ParseItem(string item)
    {
        var parts = item.Split(':');
        if (parts.Length != 2)
            throw new ArgumentException($"'{item}' should look like <productId>:<qty>, for example 6:2.");
        return (ParseNumber(parts[0], "product id"), ParseNumber(parts[1], "quantity"));
    }

    private static int ParseNumber(string text, string what) =>
        int.TryParse(text, out int value) ? value : throw new ArgumentException($"'{text}' is not a valid {what}.");
}

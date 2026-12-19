using System.Globalization;
using Microsoft.Data.Sqlite;
using OrderDesk.Core.Orders;

namespace OrderDesk.Data;

public class SqliteOrderRepository : IOrderRepository
{
    // One row per order line; Query() groups the rows back into orders.
    private const string SelectOrderLines = """
        SELECT o.order_id, o.customer_id, o.order_date, o.status,
               l.line_no, l.product_id, p.name, l.quantity, l.unit_price
        FROM orders o
        JOIN order_lines l ON l.order_id = o.order_id
        JOIN products p ON p.product_id = l.product_id
        """;

    private readonly Database _db;

    public SqliteOrderRepository(Database db) => _db = db;

    public IReadOnlyList<Order> GetAll() =>
        Query(SelectOrderLines + " ORDER BY o.order_id, l.line_no");

    public Order? GetById(int orderId) =>
        Query(SelectOrderLines + " WHERE o.order_id = $id ORDER BY l.line_no", orderId).FirstOrDefault();

    public Product? FindProduct(int productId)
    {
        using var connection = _db.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT product_id, sku, name, unit_price
            FROM products
            WHERE product_id = $id
            """;
        command.Parameters.AddWithValue("$id", productId);

        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        return new Product(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetDecimal(3));
    }

    public int Add(Order order)
    {
        using var connection = _db.Open();
        using var transaction = connection.BeginTransaction();

        using var insertOrder = connection.CreateCommand();
        insertOrder.CommandText = """
            INSERT INTO orders (customer_id, order_date, status)
            VALUES ($customer_id, $order_date, $status);
            SELECT last_insert_rowid();
            """;
        insertOrder.Parameters.AddWithValue("$customer_id", order.CustomerId);
        insertOrder.Parameters.AddWithValue("$order_date", order.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        insertOrder.Parameters.AddWithValue("$status", order.Status.ToString());
        int orderId = Convert.ToInt32(insertOrder.ExecuteScalar());

        foreach (var line in order.Lines)
        {
            using var insertLine = connection.CreateCommand();
            insertLine.CommandText = """
                INSERT INTO order_lines (order_id, line_no, product_id, quantity, unit_price)
                VALUES ($order_id, $line_no, $product_id, $quantity, $unit_price)
                """;
            insertLine.Parameters.AddWithValue("$order_id", orderId);
            insertLine.Parameters.AddWithValue("$line_no", line.LineNo);
            insertLine.Parameters.AddWithValue("$product_id", line.ProductId);
            insertLine.Parameters.AddWithValue("$quantity", line.Quantity);
            insertLine.Parameters.AddWithValue("$unit_price", line.UnitPrice);
            insertLine.ExecuteNonQuery();
        }

        transaction.Commit();
        return orderId;
    }

    private List<Order> Query(string sql, int? id = null)
    {
        using var connection = _db.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (id is not null) command.Parameters.AddWithValue("$id", id);

        var orders = new List<Order>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            int orderId = reader.GetInt32(0);
            if (orders.Count == 0 || orders[^1].Id != orderId)
            {
                orders.Add(new Order
                {
                    Id = orderId,
                    CustomerId = reader.GetInt32(1),
                    OrderDate = DateOnly.ParseExact(reader.GetString(2), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Status = Enum.Parse<OrderStatus>(reader.GetString(3)),
                });
            }

            orders[^1].Lines.Add(new OrderLine
            {
                LineNo = reader.GetInt32(4),
                ProductId = reader.GetInt32(5),
                ProductName = reader.GetString(6),
                Quantity = reader.GetInt32(7),
                UnitPrice = reader.GetDecimal(8),
            });
        }
        return orders;
    }
}

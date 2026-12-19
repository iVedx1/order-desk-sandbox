using Microsoft.Data.Sqlite;
using OrderDesk.Core.Customers;

namespace OrderDesk.Data;

public class SqliteCustomerRepository : ICustomerRepository
{
    private const string SelectCustomers = """
        SELECT customer_id, name, email, state, discount_rate
        FROM customers
        """;

    private readonly Database _db;

    public SqliteCustomerRepository(Database db) => _db = db;

    public IReadOnlyList<Customer> GetAll() => Query(SelectCustomers + " ORDER BY customer_id");

    public Customer? GetById(int customerId) =>
        Query(SelectCustomers + " WHERE customer_id = $id", customerId).FirstOrDefault();

    private List<Customer> Query(string sql, int? id = null)
    {
        using var connection = _db.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (id is not null) command.Parameters.AddWithValue("$id", id);

        var customers = new List<Customer>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            customers.Add(new Customer(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetDecimal(4)));
        }
        return customers;
    }
}

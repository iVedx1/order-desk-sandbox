namespace OrderDesk.Core.Customers;

/// <summary>Storage for customers. OrderDesk.Data implements this with SQLite.</summary>
public interface ICustomerRepository
{
    IReadOnlyList<Customer> GetAll();
    Customer? GetById(int customerId);
}

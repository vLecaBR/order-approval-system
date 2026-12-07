namespace OrderApproval.Api.Domain;

public sealed class Customer
{
    private readonly List<Order> _orders = [];

    // Customers are shared in-memory instances, so concurrent requests can add orders to the same one.
    private readonly Lock _ordersLock = new();

    public Customer(int id, string name, CustomerType customerType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Id = id;
        Name = name;
        CustomerType = customerType;
    }

    public int Id { get; }

    public string Name { get; }

    public CustomerType CustomerType { get; }

    public IReadOnlyCollection<Order> Orders
    {
        get
        {
            lock (_ordersLock)
            {
                return _orders.ToArray();
            }
        }
    }

    public void AddOrder(Order order)
    {
        if (order.CustomerId != Id)
        {
            throw new ArgumentException($"Order {order.Id} belongs to customer {order.CustomerId}.", nameof(order));
        }

        lock (_ordersLock)
        {
            _orders.Add(order);
        }
    }
}

using OrderApproval.Api.Domain;

namespace OrderApproval.UnitTests.Domain;

public class CustomerTests
{
    [Fact]
    public void AddOrder_OrderOfThisCustomer_ExposesItInOrders()
    {
        var customer = new Customer(2, "Maria Silva", CustomerType.Preferred);
        var order = TestOrders.Empty(customerId: 2);

        customer.AddOrder(order);

        Assert.Same(order, Assert.Single(customer.Orders));
    }

    [Fact]
    public void AddOrder_OrderOfAnotherCustomer_ThrowsAndAddsNothing()
    {
        var customer = new Customer(2, "Maria Silva", CustomerType.Preferred);
        var order = TestOrders.Empty(customerId: 1);

        Assert.Throws<ArgumentException>(() => customer.AddOrder(order));
        Assert.Empty(customer.Orders);
    }

    [Fact]
    public void Orders_CastToMutableCollection_RejectsChanges()
    {
        var customer = new Customer(1, "John Doe", CustomerType.Regular);
        customer.AddOrder(TestOrders.Empty(customerId: 1));
        var orders = Assert.IsAssignableFrom<ICollection<Order>>(customer.Orders);

        Assert.True(orders.IsReadOnly);
        Assert.Throws<NotSupportedException>(orders.Clear);
        Assert.Single(customer.Orders);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Customer(1, name, CustomerType.Regular));
    }
}

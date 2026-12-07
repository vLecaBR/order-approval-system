using OrderApproval.Api.Common;
using OrderApproval.Api.Domain;

namespace OrderApproval.UnitTests.Domain;

public class OrderTests
{
    private static readonly DateTime ProcessedAt = new(2026, 12, 7, 14, 1, 10, DateTimeKind.Utc);

    [Fact]
    public void Constructor_NewOrder_StartsPendingWithoutDecision()
    {
        var order = new Order(7, 3, TestOrders.CreatedAt);

        Assert.Equal(7, order.Id);
        Assert.Equal(3, order.CustomerId);
        Assert.Equal(TestOrders.CreatedAt, order.CreatedAt);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.DecisionReason);
        Assert.Null(order.ProcessedAt);
        Assert.Empty(order.Items);
    }

    [Fact]
    public void AddItem_ValidItem_AddsItemLinkedToOrder()
    {
        var order = TestOrders.Empty(id: 7);

        var item = order.AddItem("Cable Kit", 4, 450.00m);

        Assert.Same(item, Assert.Single(order.Items));
        Assert.Equal(7, item.OrderId);
        Assert.Equal("Cable Kit", item.ProductName);
        Assert.Equal(4, item.Quantity);
        Assert.Equal(450.00m, item.UnitPrice);
        Assert.Equal(1800.00m, item.LineTotal);
    }

    [Fact]
    public void AddItem_SeveralItems_NumbersThemInOrder()
    {
        var order = TestOrders.Empty();

        order.AddItem("Industrial Sensor", 3, 1200.00m);
        order.AddItem("Cable Kit", 4, 450.00m);

        Assert.Equal([1, 2], order.Items.Select(item => item.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_NonPositiveQuantity_ThrowsAndAddsNothing(int quantity)
    {
        var order = TestOrders.Empty();

        Assert.Throws<ArgumentOutOfRangeException>(() => order.AddItem("Cable Kit", quantity, 450.00m));
        Assert.Empty(order.Items);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-450)]
    public void AddItem_NonPositiveUnitPrice_ThrowsAndAddsNothing(int unitPrice)
    {
        var order = TestOrders.Empty();

        Assert.Throws<ArgumentOutOfRangeException>(() => order.AddItem("Cable Kit", 4, unitPrice));
        Assert.Empty(order.Items);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AddItem_BlankProductName_ThrowsAndAddsNothing(string productName)
    {
        var order = TestOrders.Empty();

        Assert.Throws<ArgumentException>(() => order.AddItem(productName, 4, 450.00m));
        Assert.Empty(order.Items);
    }

    [Fact]
    public void Items_CastToMutableCollection_RejectsChanges()
    {
        var order = TestOrders.WithItems((3, 100m));
        var items = Assert.IsAssignableFrom<ICollection<OrderItem>>(order.Items);

        Assert.True(items.IsReadOnly);
        Assert.Throws<NotSupportedException>(items.Clear);
        Assert.Single(order.Items);
    }

    [Theory]
    [InlineData(OrderStatus.Approved)]
    [InlineData(OrderStatus.Rejected)]
    [InlineData(OrderStatus.RequiresApproval)]
    public void ApplyDecision_PendingOrder_RecordsDecision(OrderStatus decision)
    {
        var order = TestOrders.Empty();

        var result = order.ApplyDecision(decision, "Decided by the workflow", ProcessedAt);

        Assert.True(result.IsSuccess);
        Assert.Equal(decision, order.Status);
        Assert.Equal("Decided by the workflow", order.DecisionReason);
        Assert.Equal(ProcessedAt, order.ProcessedAt);
    }

    [Theory]
    [InlineData(OrderStatus.Approved)]
    [InlineData(OrderStatus.Rejected)]
    [InlineData(OrderStatus.RequiresApproval)]
    public void ApplyDecision_OrderAlreadyDecided_ReturnsErrorAndKeepsFirstDecision(OrderStatus firstDecision)
    {
        var order = TestOrders.Empty();
        order.ApplyDecision(firstDecision, "First decision", ProcessedAt);

        var result = order.ApplyDecision(OrderStatus.Approved, "Second decision", ProcessedAt.AddMinutes(5));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal(firstDecision, order.Status);
        Assert.Equal("First decision", order.DecisionReason);
        Assert.Equal(ProcessedAt, order.ProcessedAt);
    }

    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData((OrderStatus)99)]
    public void ApplyDecision_NotAFinalStatus_ReturnsErrorAndKeepsOrderPending(OrderStatus decision)
    {
        var order = TestOrders.Empty();

        var result = order.ApplyDecision(decision, "Not a decision", ProcessedAt);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.DecisionReason);
        Assert.Null(order.ProcessedAt);
    }
}

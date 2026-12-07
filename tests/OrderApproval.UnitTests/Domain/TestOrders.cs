using OrderApproval.Api.Domain;

namespace OrderApproval.UnitTests.Domain;

internal static class TestOrders
{
    public static readonly DateTime CreatedAt = new(2026, 12, 7, 14, 0, 0, DateTimeKind.Utc);

    public static Order Empty(int id = 1, int customerId = 1) => new(id, customerId, CreatedAt);

    public static Order WithItems(params (int Quantity, decimal UnitPrice)[] items)
    {
        var order = Empty();

        foreach (var (quantity, unitPrice) in items)
        {
            order.AddItem("Industrial Sensor", quantity, unitPrice);
        }

        return order;
    }
}

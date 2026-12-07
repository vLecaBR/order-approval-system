namespace OrderApproval.Api.Domain;

public sealed class OrderItem
{
    internal OrderItem(int id, int orderId, string productName, int quantity, decimal unitPrice)
    {
        Id = id;
        OrderId = orderId;
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public int Id { get; }

    public int OrderId { get; }

    public string ProductName { get; }

    public int Quantity { get; }

    public decimal UnitPrice { get; }

    public decimal LineTotal => Quantity * UnitPrice;
}

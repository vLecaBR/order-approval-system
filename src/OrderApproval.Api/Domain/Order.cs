using OrderApproval.Api.Common;

namespace OrderApproval.Api.Domain;

public sealed class Order
{
    private readonly List<OrderItem> _items = [];

    public Order(int id, int customerId, DateTime createdAt)
    {
        Id = id;
        CustomerId = customerId;
        CreatedAt = createdAt;
    }

    public int Id { get; }

    public int CustomerId { get; }

    public OrderStatus Status { get; private set; } = OrderStatus.Pending;

    public DateTime CreatedAt { get; }

    public string? DecisionReason { get; private set; }

    public DateTime? ProcessedAt { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public OrderItem AddItem(string productName, int quantity, decimal unitPrice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productName);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unitPrice);

        var item = new OrderItem(_items.Count + 1, Id, productName, quantity, unitPrice);
        _items.Add(item);

        return item;
    }

    public Result ApplyDecision(OrderStatus decision, string? reason, DateTime processedAt)
    {
        if (Status != OrderStatus.Pending)
        {
            return Result.Failure(OrderErrors.NotPending(Id, Status));
        }

        if (decision is not (OrderStatus.Approved or OrderStatus.Rejected or OrderStatus.RequiresApproval))
        {
            return Result.Failure(OrderErrors.InvalidDecision(decision));
        }

        Status = decision;
        DecisionReason = reason;
        ProcessedAt = processedAt;

        return Result.Success();
    }
}

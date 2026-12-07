using OrderApproval.Api.Common;
using OrderApproval.Api.Domain;
using OrderApproval.Api.Integration;

namespace OrderApproval.UnitTests.Services;

internal sealed class FakeOrderEvaluationClient : IOrderEvaluationClient
{
    private int _calls;

    public int Calls => _calls;

    public List<int> EvaluatedOrderIds { get; } = [];

    public Func<int, CancellationToken, Task<Result<OrderEvaluation>>> OnEvaluate { get; set; } =
        (_, _) => Task.FromResult<Result<OrderEvaluation>>(
            new OrderEvaluation(OrderStatus.Approved, "Amount within auto-approval limit"));

    public void Returns(Result<OrderEvaluation> result) => OnEvaluate = (_, _) => Task.FromResult(result);

    public Task<Result<OrderEvaluation>> EvaluateAsync(int orderId, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);
        EvaluatedOrderIds.Add(orderId);

        return OnEvaluate(orderId, cancellationToken);
    }
}

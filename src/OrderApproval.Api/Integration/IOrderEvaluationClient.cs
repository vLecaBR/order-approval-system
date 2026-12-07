using OrderApproval.Api.Common;

namespace OrderApproval.Api.Integration;

public interface IOrderEvaluationClient
{
    Task<Result<OrderEvaluation>> EvaluateAsync(int orderId, CancellationToken cancellationToken);
}

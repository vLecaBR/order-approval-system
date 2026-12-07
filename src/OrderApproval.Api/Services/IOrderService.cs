using OrderApproval.Api.Common;
using OrderApproval.Api.Contracts;

namespace OrderApproval.Api.Services;

public interface IOrderService
{
    Task<Result<OrderResponse>> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken);

    Task<Result<OrderResponse>> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderResponse>> ListAsync(CancellationToken cancellationToken);

    Task<Result<OrderResponse>> ProcessAsync(int id, CancellationToken cancellationToken);
}

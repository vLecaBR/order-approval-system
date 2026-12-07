using System.Text.Json;
using Microsoft.Extensions.Options;
using OrderApproval.Api.Common;
using OrderApproval.Api.Domain;

namespace OrderApproval.Api.Integration;

public sealed class NodeRedOrderEvaluationClient(
    HttpClient httpClient,
    IOptions<NodeRedOptions> options,
    ILogger<NodeRedOrderEvaluationClient> logger) : IOrderEvaluationClient
{
    private readonly NodeRedOptions _options = options.Value;

    public async Task<Result<OrderEvaluation>> EvaluateAsync(int orderId, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                _options.EvaluatePath, new EvaluateOrderRequest(orderId), cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return EvaluationErrors.UnexpectedStatus(response.StatusCode);
            }

            var body = await response.Content.ReadFromJsonAsync<EvaluateOrderResponse>(cancellationToken);

            return ToEvaluation(orderId, body);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Evaluation request for order {OrderId} could not reach the service", orderId);
            return EvaluationErrors.Unavailable;
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(
                exception,
                "Evaluation request for order {OrderId} timed out after {TimeoutSeconds} seconds",
                orderId,
                _options.TimeoutSeconds);
            return EvaluationErrors.TimedOut(_options.TimeoutSeconds);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Evaluation response for order {OrderId} is not valid JSON", orderId);
            return EvaluationErrors.InvalidBody;
        }
    }

    private Result<OrderEvaluation> ToEvaluation(int orderId, EvaluateOrderResponse? body)
    {
        if (body is null)
        {
            return EvaluationErrors.InvalidBody;
        }

        if (body.OrderId != orderId)
        {
            return EvaluationErrors.OrderMismatch(orderId, body.OrderId);
        }

        if (ToDecision(body.Decision) is not { } decision)
        {
            logger.LogWarning(
                "Evaluation response for order {OrderId} has unknown decision {Decision}", orderId, body.Decision);
            return EvaluationErrors.UnknownDecision;
        }

        return new OrderEvaluation(decision, body.Reason);
    }

    private static OrderStatus? ToDecision(string? decision) => decision switch
    {
        "Approved" => OrderStatus.Approved,
        "Rejected" => OrderStatus.Rejected,
        "RequiresApproval" => OrderStatus.RequiresApproval,
        _ => null
    };

    private sealed record EvaluateOrderRequest(int OrderId);

    private sealed record EvaluateOrderResponse(int? OrderId, string? Decision, string? Reason);
}

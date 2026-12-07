using System.Net.Mime;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using OrderApproval.Api.Common;
using OrderApproval.Api.Contracts;
using OrderApproval.Api.Services;
using OrderApproval.Api.Validation;

namespace OrderApproval.Api.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IOrderService orders, IValidator<CreateOrderRequest> validator) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, MediaTypeNames.Application.ProblemJson)]
    public async Task<IActionResult> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            validation.AddToModelState(ModelState);
            return ValidationProblem(ModelState);
        }

        var result = await orders.CreateAsync(request, cancellationToken);

        return result.ToActionResult(this, order => CreatedAtAction(nameof(GetById), new { id = order.Id }, order));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await orders.GetByIdAsync(id, cancellationToken);

        return result.ToActionResult(this, Ok);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<OrderResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await orders.ListAsync(cancellationToken));

    [HttpPost("{id:int}/process")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status504GatewayTimeout, MediaTypeNames.Application.ProblemJson)]
    public async Task<IActionResult> Process(int id, CancellationToken cancellationToken)
    {
        var result = await orders.ProcessAsync(id, cancellationToken);

        return result.ToActionResult(this, Ok);
    }
}

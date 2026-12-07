using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using OrderApproval.Api.Contracts;
using OrderApproval.Api.Services;

namespace OrderApproval.Api.Controllers;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController(ICustomerService customers) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CustomerResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await customers.ListAsync(cancellationToken));
}

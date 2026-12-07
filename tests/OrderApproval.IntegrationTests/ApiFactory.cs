using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrderApproval.Api.Integration;

namespace OrderApproval.IntegrationTests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public FakeOrderEvaluationClient Evaluation { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IOrderEvaluationClient>();
            services.AddSingleton<IOrderEvaluationClient>(Evaluation);
        });
}

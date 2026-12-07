using OrderApproval.Api.Domain.Pricing;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

builder.Services.AddOptions<PricingOptions>()
    .BindConfiguration(PricingOptions.SectionName)
    .Validate(options => options.HasValidDiscountRate, "Pricing:PreferredDiscountRate must be between 0 and 1.")
    .ValidateOnStart();
builder.Services.AddSingleton<IPricingStrategyFactory, PricingStrategyFactory>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;

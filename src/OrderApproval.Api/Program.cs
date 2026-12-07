using System.Text.Json.Serialization;
using FluentValidation;
using OrderApproval.Api.Contracts;
using OrderApproval.Api.Domain.Pricing;
using OrderApproval.Api.Infrastructure;
using OrderApproval.Api.Repositories;
using OrderApproval.Api.Services;
using OrderApproval.Api.Validation;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// The OpenAPI document reads these options, not the MVC ones, to describe enums.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddHealthChecks();

builder.Services.AddOptions<PricingOptions>()
    .BindConfiguration(PricingOptions.SectionName)
    .Validate(options => options.HasValidDiscountRate, "Pricing:PreferredDiscountRate must be between 0 and 1.")
    .ValidateOnStart();
builder.Services.AddSingleton<IPricingStrategyFactory, PricingStrategyFactory>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ICustomerRepository, InMemoryCustomerRepository>();
builder.Services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
builder.Services.AddSingleton<IValidator<CreateOrderRequest>, CreateOrderRequestValidator>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapControllers();
app.MapHealthChecks("/health");

await app.Services.GetRequiredService<ICustomerRepository>().SeedCustomersAsync();

await app.RunAsync();

public partial class Program;

using FluentValidation;
using OrderApproval.Api.Contracts;

namespace OrderApproval.Api.Validation;

public sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(request => request)
            .Must(request => request.CustomerId.HasValue != (request.Customer is not null))
            .OverridePropertyName(nameof(CreateOrderRequest.Customer))
            .WithMessage("Provide either customerId or customer, not both.");

        RuleFor(request => request.Customer!).ChildRules(customer =>
        {
            customer.RuleFor(c => c.Name)
                .NotEmpty()
                .WithMessage("Customer name is required.");

            customer.RuleFor(c => c.CustomerType)
                .Must(customerType => customerType.HasValue && Enum.IsDefined(customerType.Value))
                .WithMessage("Customer type must be Regular or Preferred.");
        });

        RuleFor(request => request.Items)
            .NotEmpty()
            .WithMessage("An order needs at least one item.");

        RuleForEach(request => request.Items)
            .NotNull()
            .WithMessage("An item cannot be null.")
            .ChildRules(item =>
            {
                item.RuleFor(i => i.ProductName)
                    .NotEmpty()
                    .WithMessage("Product name is required.");

                item.RuleFor(i => i.Quantity)
                    .GreaterThan(0)
                    .WithMessage("Quantity must be greater than zero.");

                item.RuleFor(i => i.UnitPrice)
                    .GreaterThan(0)
                    .WithMessage("Unit price must be greater than zero.");
            });
    }
}

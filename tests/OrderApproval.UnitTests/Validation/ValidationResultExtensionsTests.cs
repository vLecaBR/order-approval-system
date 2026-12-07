using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrderApproval.Api.Validation;

namespace OrderApproval.UnitTests.Validation;

public class ValidationResultExtensionsTests
{
    [Fact]
    public void AddToModelState_NestedPropertyPath_UsesJsonPropertyNames()
    {
        var validation = new ValidationResult(
        [
            new ValidationFailure("Items[1].UnitPrice", "Unit price must be greater than zero."),
            new ValidationFailure("Customer.CustomerType", "Customer type must be Regular or Preferred.")
        ]);
        var modelState = new ModelStateDictionary();

        validation.AddToModelState(modelState);

        Assert.Equal(["customer.customerType", "items[1].unitPrice"], modelState.Keys.Order());
        Assert.Equal(
            "Unit price must be greater than zero.",
            Assert.Single(modelState["items[1].unitPrice"]!.Errors).ErrorMessage);
    }
}

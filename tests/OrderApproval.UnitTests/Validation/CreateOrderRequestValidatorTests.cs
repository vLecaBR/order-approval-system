using FluentValidation.TestHelper;
using OrderApproval.Api.Contracts;
using OrderApproval.Api.Domain;
using OrderApproval.Api.Validation;

namespace OrderApproval.UnitTests.Validation;

public class CreateOrderRequestValidatorTests
{
    private static readonly CreateOrderItemRequest ValidItem = new("Cable Kit", 4, 450.00m);
    private static readonly CreateCustomerRequest ValidCustomer = new("Maria Silva", CustomerType.Preferred);

    private readonly CreateOrderRequestValidator _validator = new();

    [Fact]
    public void Validate_ExistingCustomerWithItems_Passes()
    {
        var request = new CreateOrderRequest(1, null, [ValidItem]);

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_NewCustomerWithItems_Passes()
    {
        var request = new CreateOrderRequest(null, ValidCustomer, [ValidItem]);

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_CustomerIdAndCustomerTogether_Fails()
    {
        var request = new CreateOrderRequest(1, ValidCustomer, [ValidItem]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Customer");
    }

    [Fact]
    public void Validate_NeitherCustomerIdNorCustomer_Fails()
    {
        var request = new CreateOrderRequest(null, null, [ValidItem]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Customer");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_NewCustomerWithoutName_Fails(string? name)
    {
        var request = new CreateOrderRequest(null, ValidCustomer with { Name = name }, [ValidItem]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Customer.Name");
    }

    [Theory]
    [InlineData(null)]
    [InlineData((CustomerType)99)]
    public void Validate_NewCustomerWithoutKnownType_Fails(CustomerType? customerType)
    {
        var request = new CreateOrderRequest(null, ValidCustomer with { CustomerType = customerType }, [ValidItem]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Customer.CustomerType");
    }

    [Fact]
    public void Validate_ItemsMissing_Fails()
    {
        var request = new CreateOrderRequest(1, null, null);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Items");
    }

    [Fact]
    public void Validate_ItemsEmpty_Fails()
    {
        var request = new CreateOrderRequest(1, null, []);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Items");
    }

    [Fact]
    public void Validate_NullItem_Fails()
    {
        var request = new CreateOrderRequest(1, null, [ValidItem, null!]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Items[1]");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_ItemWithoutProductName_FailsForThatItem(string? productName)
    {
        var request = new CreateOrderRequest(1, null, [ValidItem, ValidItem with { ProductName = productName }]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Items[1].ProductName");
        result.ShouldNotHaveValidationErrorFor("Items[0].ProductName");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_ItemWithNonPositiveQuantity_FailsForThatItem(int quantity)
    {
        var request = new CreateOrderRequest(1, null, [ValidItem, ValidItem with { Quantity = quantity }]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Items[1].Quantity");
        result.ShouldNotHaveValidationErrorFor("Items[0].Quantity");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-450)]
    public void Validate_ItemWithNonPositiveUnitPrice_FailsForThatItem(int unitPrice)
    {
        var request = new CreateOrderRequest(1, null, [ValidItem, ValidItem with { UnitPrice = unitPrice }]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Items[1].UnitPrice");
        result.ShouldNotHaveValidationErrorFor("Items[0].UnitPrice");
    }
}

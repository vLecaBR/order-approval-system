using System.Text.Json;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace OrderApproval.Api.Validation;

public static class ValidationResultExtensions
{
    public static void AddToModelState(this ValidationResult validation, ModelStateDictionary modelState)
    {
        foreach (var failure in validation.Errors)
        {
            modelState.AddModelError(ToJsonPath(failure.PropertyName), failure.ErrorMessage);
        }
    }

    private static string ToJsonPath(string propertyPath) =>
        string.Join('.', propertyPath.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}

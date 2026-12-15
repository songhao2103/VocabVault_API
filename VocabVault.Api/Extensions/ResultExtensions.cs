using Microsoft.AspNetCore.Mvc;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Api.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result)
    {
        if (result.IsSuccess)
        {
            return controller.Ok(result.Value);
        }

        return controller.ToProblem(result.Error!);
    }

    public static IResult ToProblem(this Result result)
    {
        var error = result.Error!;
        if (error is ValidationError v) return Results.ValidationProblem(v.Errors);

        var status = error.Type switch
        {
            ErrorType.Validation => 400,
            ErrorType.Unauthorized => 401,
            ErrorType.Forbidden => 403,
            ErrorType.NotFound => 404,
            ErrorType.Conflict => 409,
            _ => 422
        };
        return Results.Problem(statusCode: status, title: error.Code, detail: error.Message);
    }

    private static IActionResult ToProblem(this ControllerBase controller, Error error)
    {
        if (error is ValidationError validationError)
        {
            return controller.BadRequest(new ValidationProblemDetails(validationError.Errors));
        }

        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status422UnprocessableEntity
        };

        return controller.Problem(statusCode: status, title: error.Code, detail: error.Message);
    }

    public static IResult Match<T>(this Result<T> result, Func<T, IResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value) : result.ToProblem();
}

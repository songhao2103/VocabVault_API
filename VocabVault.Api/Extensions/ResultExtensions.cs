using Microsoft.AspNetCore.Mvc;
using VocabVault.Domain.Common.Results;
using VocabVault.Api.Models;

namespace VocabVault.Api.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result)
    {
        if (result.IsSuccess)
        {
            return controller.StatusCode(
                StatusCodes.Status200OK,
                new ApiResponse<T>(true, result.Value, null, StatusCodes.Status200OK));
        }

        return controller.ToErrorResult(result.Error!);
    }

    public static IResult ToProblem(this Result result)
    {
        var error = result.Error!;
        var status = GetStatusCode(error);
        return Results.Json(CreateErrorResponse(error, status), statusCode: status);
    }

    private static IActionResult ToErrorResult(this ControllerBase controller, Error error)
    {
        var status = GetStatusCode(error);
        return controller.StatusCode(status, CreateErrorResponse(error, status));
    }

    public static IResult Match<T>(this Result<T> result, Func<T, IResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value) : result.ToProblem();

    private static int GetStatusCode(Error error) => error.Type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
        ErrorType.ServiceUnavailable => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status422UnprocessableEntity
    };

    private static ApiResponse<object> CreateErrorResponse(Error error, int statusCode)
    {
        var details = error is ValidationError validationError
            ? validationError.Errors
            : null;

        return new ApiResponse<object>(
            false,
            null,
            new ApiErrorResponse(error.Code, error.Message, details),
            statusCode);
    }
}

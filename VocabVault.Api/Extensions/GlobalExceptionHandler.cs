using Microsoft.AspNetCore.Diagnostics;
using VocabVault.Api.Models;

namespace VocabVault.Api.Extensions;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception ex, CancellationToken ct)
    {
        logger.LogError(ex, "Unhandled exception");
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(
            new ApiResponse<object>(
                false,
                null,
                new ApiErrorResponse("Server.Error", "An unexpected error occurred."),
                StatusCodes.Status500InternalServerError),
            ct);
        return true;
    }
}

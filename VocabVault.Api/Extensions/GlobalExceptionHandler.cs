using Microsoft.AspNetCore.Diagnostics;

namespace VocabVault.Api.Extensions;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception ex, CancellationToken ct)
    {
        logger.LogError(ex, "Unhandled exception");
        await Results.Problem(statusCode: 500, title: "Server.Error").ExecuteAsync(context);
        return true;
    }
}

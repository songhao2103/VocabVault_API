using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using VocabVault.Api.Models;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Extensions;

/// <summary>
/// Giữ hành vi mặc định (Challenge/Forbid qua JwtBearer: status code, header WWW-Authenticate)
/// nhưng ghi thêm body theo format ApiResponse chung của dự án.
/// </summary>
public sealed class ApiAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);

        if (context.Response.HasStarted) return;

        if (authorizeResult.Challenged)
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized,
                new ApiErrorResponse("Auth.Unauthenticated", "Bạn chưa đăng nhập hoặc token không hợp lệ."));
        }
        else if (authorizeResult.Forbidden)
        {
            var missing = authorizeResult.AuthorizationFailure?.FailedRequirements
                .OfType<PermissionRequirement>()
                .Select(x => x.PermissionCode)
                .ToArray() ?? [];

            var message = missing.Length > 0
                ? $"Bạn không có quyền: {string.Join(", ", missing)}."
                : "Bạn không có quyền thực hiện thao tác này.";

            await WriteAsync(context, StatusCodes.Status403Forbidden, new ApiErrorResponse("Auth.Forbidden", message));
        }
    }

    private static Task WriteAsync(HttpContext context, int statusCode, ApiErrorResponse error)
    {
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(new ApiResponse<object>(false, null, error, statusCode));
    }
}

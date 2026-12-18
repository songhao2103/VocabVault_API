using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using VocabVault.Application.Interfaces;

namespace VocabVault.Infrastructure.Authorization;

internal class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IPermissionService _permissionService;
    private readonly ILogger<PermissionAuthorizationHandler> _logger;

    public PermissionAuthorizationHandler(ICurrentUserService currentUserService, IPermissionService permissionService, ILogger<PermissionAuthorizationHandler> logger)
    {
        _currentUserService = currentUserService;
        _permissionService = permissionService;
        _logger = logger;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {

        var userId = _currentUserService.GetCurrentUserId();
        if (userId is null)
        {
            return;
        }
        var permissions = await _permissionService.GetPermissionsAsync(userId.Value);

        if (permissions.Contains(requirement.PermissionCode))
        {
            context.Succeed(requirement);
            return;
        }

        _logger.LogWarning(
            "User {UserId} is missing permission {PermissionCode}",
            userId.Value,
            requirement.PermissionCode);
    }
}

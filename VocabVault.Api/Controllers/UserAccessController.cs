using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Authorization.Commands;
using VocabVault.Application.Features.Authorization.Queries;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[Route("api/users")]
public sealed class UserAccessController(IMediator mediator) : ApiController(mediator)
{
    /// <summary>Lấy danh sách permission hiệu lực của người dùng hiện tại (UserId lấy từ JWT).</summary>
    [HttpGet("me/permissions")]
    public async Task<IActionResult> GetMyPermissions(CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetMyPermissionsQuery(), cancellationToken));

    [HasPermission(PermissionCodes.UserAccess.View)]
    [HttpGet("{userId:guid}/roles")]
    public async Task<IActionResult> GetRoles(Guid userId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetUserRolesQuery(userId), cancellationToken));

    [HasPermission(PermissionCodes.UserAccess.View)]
    [HttpGet("{userId:guid}/permissions")]
    public async Task<IActionResult> GetPermissions(Guid userId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetUserDirectPermissionsQuery(userId), cancellationToken));

    [HasPermission(PermissionCodes.UserAccess.View)]
    [HttpGet("{userId:guid}/effective-permissions")]
    public async Task<IActionResult> GetEffectivePermissions(Guid userId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetUserEffectivePermissionsQuery(userId), cancellationToken));

    [HasPermission(PermissionCodes.UserAccess.Manage)]
    [HttpPost("{userId:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> AssignRole(Guid userId, Guid roleId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new AssignRoleToUserCommand(userId, roleId), cancellationToken));

    [HasPermission(PermissionCodes.UserAccess.Manage)]
    [HttpDelete("{userId:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> RemoveRole(Guid userId, Guid roleId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new RemoveRoleFromUserCommand(userId, roleId), cancellationToken));

    [HasPermission(PermissionCodes.UserAccess.Manage)]
    [HttpPost("{userId:guid}/permissions/{permissionId:guid}")]
    public async Task<IActionResult> AssignPermission(Guid userId, Guid permissionId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new AssignPermissionToUserCommand(userId, permissionId), cancellationToken));

    [HasPermission(PermissionCodes.UserAccess.Manage)]
    [HttpDelete("{userId:guid}/permissions/{permissionId:guid}")]
    public async Task<IActionResult> RemovePermission(Guid userId, Guid permissionId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new RemovePermissionFromUserCommand(userId, permissionId), cancellationToken));
}

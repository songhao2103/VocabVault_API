using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Authorization.Commands;
using VocabVault.Application.Features.Authorization.Queries;
using VocabVault_API.Abstractions;

namespace VocabVault.Api.Controllers;

[Route("api/users")]
public sealed class UserAccessController(IMediator mediator) : ApiController(mediator)
{
    [HttpGet("{userId:guid}/roles")]
    public async Task<IActionResult> GetRoles(Guid userId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetUserRolesQuery(userId), cancellationToken));

    [HttpGet("{userId:guid}/permissions")]
    public async Task<IActionResult> GetPermissions(Guid userId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetUserDirectPermissionsQuery(userId), cancellationToken));

    [HttpGet("{userId:guid}/effective-permissions")]
    public async Task<IActionResult> GetEffectivePermissions(Guid userId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetUserEffectivePermissionsQuery(userId), cancellationToken));

    [HttpPost("{userId:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> AssignRole(Guid userId, Guid roleId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new AssignRoleToUserCommand(userId, roleId), cancellationToken));

    [HttpDelete("{userId:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> RemoveRole(Guid userId, Guid roleId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new RemoveRoleFromUserCommand(userId, roleId), cancellationToken));

    [HttpPost("{userId:guid}/permissions/{permissionId:guid}")]
    public async Task<IActionResult> AssignPermission(Guid userId, Guid permissionId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new AssignPermissionToUserCommand(userId, permissionId), cancellationToken));

    [HttpDelete("{userId:guid}/permissions/{permissionId:guid}")]
    public async Task<IActionResult> RemovePermission(Guid userId, Guid permissionId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new RemovePermissionFromUserCommand(userId, permissionId), cancellationToken));
}

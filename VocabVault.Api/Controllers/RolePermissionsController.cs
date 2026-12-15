using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Authorization.Commands;
using VocabVault_API.Abstractions;

namespace VocabVault.Api.Controllers;

[Route("api/roles")]
public sealed class RolePermissionsController(IMediator mediator) : ApiController(mediator)
{
    [HttpPost("{roleId:guid}/permissions/{permissionId:guid}")]
    public async Task<IActionResult> Assign(Guid roleId, Guid permissionId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new AssignPermissionToRoleCommand(roleId, permissionId), cancellationToken));

    [HttpDelete("{roleId:guid}/permissions/{permissionId:guid}")]
    public async Task<IActionResult> Remove(Guid roleId, Guid permissionId, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new RemovePermissionFromRoleCommand(roleId, permissionId), cancellationToken));
}

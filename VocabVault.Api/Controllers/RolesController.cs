using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Authorization.Commands;
using VocabVault.Application.Features.Authorization.Queries;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[HasPermission(PermissionCodes.Role.View)]
public sealed class RolesController(IMediator mediator) : ApiController(mediator)
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetRolesQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetRoleByIdQuery(id), cancellationToken));

    [HttpGet("{id:guid}/permissions")]
    public async Task<IActionResult> GetPermissions(Guid id, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetRolePermissionsQuery(id), cancellationToken));
}

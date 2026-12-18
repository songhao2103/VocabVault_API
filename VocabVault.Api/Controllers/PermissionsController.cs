using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Authorization.Queries;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[HasPermission(PermissionCodes.Permission.View)]
public sealed class PermissionsController(IMediator mediator) : ApiController(mediator)
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetPermissionsQuery(), cancellationToken));

    [HttpGet("resource/{resource}")]
    public async Task<IActionResult> GetByResource(string resource, CancellationToken cancellationToken) => FromResult(await _mediator.Send(new GetPermissionsByResourceQuery(resource), cancellationToken));
}

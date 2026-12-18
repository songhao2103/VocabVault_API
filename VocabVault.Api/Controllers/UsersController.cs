using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Users.Queries;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[Route("api/users")]
[HasPermission(PermissionCodes.User.View)]
public sealed class UsersController(IMediator mediator) : ApiController(mediator)
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new GetUsersQuery(), cancellationToken));
}

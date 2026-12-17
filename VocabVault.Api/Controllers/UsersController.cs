using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Users.Queries;
using VocabVault_API.Abstractions;

namespace VocabVault.Api.Controllers;

[Route("api/users")]
public sealed class UsersController(IMediator mediator) : ApiController(mediator)
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new GetUsersQuery(), cancellationToken));
}

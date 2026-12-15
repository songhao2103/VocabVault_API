using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Auth.Commands;
using VocabVault_API.Abstractions;

namespace VocabVault.Api.Controllers;

public class AuthController : ApiController
{
    public AuthController(IMediator mediator) : base(mediator)
    {
    }
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Create(LoginCommand loginCommand, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(loginCommand, cancellationToken);
        return FromResult(result);
    }
}

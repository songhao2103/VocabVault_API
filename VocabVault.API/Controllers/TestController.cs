using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Test;
using VocabVault_API.Abstractions;

namespace VocabVault_API.Controllers;

public class TestController : ApiController
{
    public TestController(IMediator mediator) : base(mediator)
    {
    }
    [HttpPost("")]
    public async Task<IActionResult> Create(TestCommand testCommand, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(testCommand, cancellationToken);
        return FromResult(result);
    }
}

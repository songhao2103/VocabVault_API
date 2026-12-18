using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Vocabulary.Queries;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[Route("api/topics")]
[HasPermission(PermissionCodes.Vocabulary.View)]
public sealed class TopicsController(IMediator mediator) : ApiController(mediator)
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new GetTopicsQuery(), cancellationToken));
}

using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Common.Authorization;
using VocabVault.Application.Features.Dashboard.Queries;
using VocabVault.Infrastructure.Authorization;
using VocabVault_API.Abstractions;

namespace VocabVault.Api.Controllers;

[Route("api/dashboard")]
public sealed class DashboardController(IMediator mediator) : ApiController(mediator)
{
    [HasPermission(PermissionCodes.Vocabulary.View)]
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new GetDashboardStatsQuery(), cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.View)]
    [HttpGet("unlearned-words")]
    public async Task<IActionResult> GetUnlearnedWords(
        [FromQuery] GetDashboardUnlearnedWordsQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));
}

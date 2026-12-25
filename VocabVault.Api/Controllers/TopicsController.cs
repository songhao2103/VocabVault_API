using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Vocabulary.Commands;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Application.Features.Vocabulary.Queries;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[Route("api/topics")]
public sealed class TopicsController(IMediator mediator) : ApiController(mediator)
{
    [HasPermission(PermissionCodes.Vocabulary.View)]
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new GetTopicsQuery(), cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Create)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateTopicCommand command, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(command, cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Update)]
    [HttpPut("{topicId:guid}")]
    public async Task<IActionResult> Update(Guid topicId, UpdateTopicRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new UpdateTopicCommand(topicId, request.Name, request.Description), cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Delete)]
    [HttpDelete("{topicId:guid}")]
    public async Task<IActionResult> Delete(Guid topicId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new DeleteTopicCommand(topicId), cancellationToken));
}

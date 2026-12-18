using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Vocabulary.Commands;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[Route("api/word-examples")]
[HasPermission(PermissionCodes.Vocabulary.Update)]
public sealed class WordExamplesController(IMediator mediator) : ApiController(mediator)
{
    [HttpPut("{exampleId:guid}")]
    public async Task<IActionResult> Update(Guid exampleId, WordExampleRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(
            new UpdateWordExampleCommand(exampleId, request.EnglishText, request.VietnameseText, request.Note), cancellationToken));

    [HttpDelete("{exampleId:guid}")]
    public async Task<IActionResult> Delete(Guid exampleId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new DeleteWordExampleCommand(exampleId), cancellationToken));
}

using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Vocabulary.Commands;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[Route("api/word-senses")]
[HasPermission(PermissionCodes.Vocabulary.Update)]
public sealed class WordSensesController(IMediator mediator) : ApiController(mediator)
{
    [HttpPut("{senseId:guid}")]
    public async Task<IActionResult> Update(Guid senseId, WordSenseRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(
            new UpdateWordSenseCommand(senseId, request.PartOfSpeech, request.VietnameseMeaning, request.EnglishDefinition, request.SenseOrder, request.Note),
            cancellationToken));

    [HttpDelete("{senseId:guid}")]
    public async Task<IActionResult> Delete(Guid senseId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new DeleteWordSenseCommand(senseId), cancellationToken));

    [HttpPost("{senseId:guid}/examples")]
    public async Task<IActionResult> AddExample(Guid senseId, WordExampleRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(
            new AddWordExampleCommand(senseId, request.EnglishText, request.VietnameseText, request.Note), cancellationToken));
}

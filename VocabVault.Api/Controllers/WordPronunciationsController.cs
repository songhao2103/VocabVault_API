using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Vocabulary.Commands;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[Route("api/word-pronunciations")]
[HasPermission(PermissionCodes.Vocabulary.Update)]
public sealed class WordPronunciationsController(IMediator mediator) : ApiController(mediator)
{
    [HttpPut("{pronunciationId:guid}")]
    public async Task<IActionResult> Update(Guid pronunciationId, WordPronunciationRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(
            new UpdateWordPronunciationCommand(pronunciationId, request.Accent, request.Ipa, request.AudioUrl, request.AudioSource), cancellationToken));

    [HttpDelete("{pronunciationId:guid}")]
    public async Task<IActionResult> Delete(Guid pronunciationId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new DeleteWordPronunciationCommand(pronunciationId), cancellationToken));
}

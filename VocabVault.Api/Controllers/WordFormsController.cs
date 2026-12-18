using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Vocabulary.Commands;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[Route("api/word-forms")]
[HasPermission(PermissionCodes.Vocabulary.Update)]
public sealed class WordFormsController(IMediator mediator) : ApiController(mediator)
{
    [HttpPut("{formId:guid}")]
    public async Task<IActionResult> Update(Guid formId, WordFormRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new UpdateWordFormCommand(formId, request.FormType, request.FormText, request.Note), cancellationToken));

    [HttpDelete("{formId:guid}")]
    public async Task<IActionResult> Delete(Guid formId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new DeleteWordFormCommand(formId), cancellationToken));

    [HttpPost("{formId:guid}/pronunciations")]
    public async Task<IActionResult> AddPronunciation(Guid formId, WordPronunciationRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(
            new AddWordPronunciationCommand(formId, request.Accent, request.Ipa, request.AudioUrl, request.AudioSource), cancellationToken));
}

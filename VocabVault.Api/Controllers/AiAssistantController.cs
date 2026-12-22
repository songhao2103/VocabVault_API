using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.AiAssistant.Queries;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[Route("api/ai")]
[HasPermission(PermissionCodes.AiAssistant.Use)]
public sealed class AiAssistantController(IMediator mediator) : ApiController(mediator)
{
    [HttpPost("translate-word")]
    public async Task<IActionResult> TranslateWord(TranslateWordQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));

    [HttpPost("translate-text")]
    public async Task<IActionResult> TranslateText(TranslateTextQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));

    /// <summary>
    /// Tra nhanh text bôi đen (app desktop). Từ/cụm từ ngắn: tra sổ từ trước, chưa có mới gọi AI.
    /// Câu dài: dịch bằng AI, không lưu được vào sổ.
    /// </summary>
    [HttpPost("quick-lookup")]
    [HasPermission(PermissionCodes.Vocabulary.View)]
    public async Task<IActionResult> QuickLookup(QuickLookupQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));

    [HttpPost("check-word")]
    public async Task<IActionResult> CheckWord(CheckWordQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));

    [HttpPost("check-sentence")]
    public async Task<IActionResult> CheckSentence(CheckSentenceQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));

    [HttpPost("check-sense")]
    public async Task<IActionResult> CheckSense(CheckSenseQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));

    [HttpPost("check-translation")]
    public async Task<IActionResult> CheckTranslation(CheckTranslationQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));

    [HttpPost("check-word-form")]
    public async Task<IActionResult> CheckWordForm(CheckWordFormQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));

    [HttpPost("suggest-word-forms")]
    public async Task<IActionResult> SuggestWordForms(SuggestWordFormsQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));

    [HttpPost("ask")]
    public async Task<IActionResult> Ask(AskAiQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));
}

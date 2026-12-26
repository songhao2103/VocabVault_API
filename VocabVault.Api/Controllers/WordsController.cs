using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Vocabulary.Commands;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Application.Features.Vocabulary.Queries;
using VocabVault_API.Abstractions;
using VocabVault.Application.Common.Authorization;
using VocabVault.Infrastructure.Authorization;

namespace VocabVault.Api.Controllers;

[Route("api/words")]
public sealed class WordsController(IMediator mediator) : ApiController(mediator)
{
    [HasPermission(PermissionCodes.Vocabulary.View)]
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] GetWordsQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.View)]
    [HttpGet("{wordId:guid}")]
    public async Task<IActionResult> GetById(Guid wordId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new GetWordByIdQuery(wordId), cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Create)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateWordCommand command, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(command, cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Update)]
    [HttpPut("{wordId:guid}")]
    public async Task<IActionResult> Update(Guid wordId, UpdateWordRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new UpdateWordCommand(wordId, request.Text, request.Note, request.Popularity), cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Update)]
    [HttpPut("{wordId:guid}/learned")]
    public async Task<IActionResult> SetLearned(Guid wordId, SetWordLearnedRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new SetWordLearnedCommand(wordId, request.IsLearned), cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Delete)]
    [HttpDelete("{wordId:guid}")]
    public async Task<IActionResult> Delete(Guid wordId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new DeleteWordCommand(wordId), cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Update)]
    [HttpPost("{wordId:guid}/senses")]
    public async Task<IActionResult> AddSense(Guid wordId, WordSenseRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(
            new AddWordSenseCommand(wordId, request.PartOfSpeech, request.VietnameseMeaning, request.EnglishDefinition, request.SenseOrder, request.Note),
            cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Update)]
    [HttpPost("{wordId:guid}/forms")]
    public async Task<IActionResult> AddForm(Guid wordId, WordFormRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new AddWordFormCommand(wordId, request.FormType, request.FormText, request.Note), cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Update)]
    [HttpPost("{wordId:guid}/relations")]
    public async Task<IActionResult> AddRelation(Guid wordId, AddWordRelationRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(
            new AddWordRelationCommand(wordId, request.TargetWordId, request.RelationType, request.Note), cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Update)]
    [HttpDelete("{wordId:guid}/relations/{relationId:guid}")]
    public async Task<IActionResult> RemoveRelation(Guid wordId, Guid relationId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new RemoveWordRelationCommand(wordId, relationId), cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Update)]
    [HttpPost("{wordId:guid}/topics")]
    public async Task<IActionResult> AssignTopics(Guid wordId, AssignWordTopicsRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new AssignWordTopicsCommand(wordId, request.TopicIds), cancellationToken));

    [HasPermission(PermissionCodes.Vocabulary.Update)]
    [HttpDelete("{wordId:guid}/topics/{topicId:guid}")]
    public async Task<IActionResult> RemoveTopic(Guid wordId, Guid topicId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new RemoveWordTopicCommand(wordId, topicId), cancellationToken));
}

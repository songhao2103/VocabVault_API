using MediatR;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Common.Authorization;
using VocabVault.Application.Features.Exercises.Commands;
using VocabVault.Application.Features.Exercises.Dtos;
using VocabVault.Application.Features.Exercises.Queries;
using VocabVault.Infrastructure.Authorization;
using VocabVault_API.Abstractions;

namespace VocabVault.Api.Controllers;

[Route("api/exercises")]
[HasPermission(PermissionCodes.Exercise.Use)]
public sealed class ExercisesController(IMediator mediator) : ApiController(mediator)
{
    /// <summary>Các dạng bài kèm số từ trong sổ đủ dữ liệu cho từng dạng.</summary>
    [HttpGet("types")]
    public async Task<IActionResult> GetTypes([FromQuery] Guid? topicId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new GetExerciseTypesQuery(topicId), cancellationToken));

    [HttpPost("sessions")]
    public async Task<IActionResult> Generate(GenerateExerciseCommand command, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(command, cancellationToken));

    [HttpGet("sessions")]
    public async Task<IActionResult> GetSessions([FromQuery] GetExerciseSessionsQuery query, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(query, cancellationToken));

    [HttpGet("sessions/{sessionId:guid}")]
    public async Task<IActionResult> GetSession(Guid sessionId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new GetExerciseSessionByIdQuery(sessionId), cancellationToken));

    [HttpPost("sessions/{sessionId:guid}/abandon")]
    public async Task<IActionResult> Abandon(Guid sessionId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new AbandonExerciseCommand(sessionId), cancellationToken));

    [HttpPost("questions/{questionId:guid}/answer")]
    public async Task<IActionResult> Answer(Guid questionId, AnswerQuestionRequest request, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(
            new AnswerQuestionCommand(questionId, request.Answer, request.Pairs, request.Skip), cancellationToken));

    [HttpPost("questions/{questionId:guid}/report")]
    public async Task<IActionResult> Report(Guid questionId, CancellationToken cancellationToken)
        => FromResult(await _mediator.Send(new ReportQuestionCommand(questionId), cancellationToken));
}

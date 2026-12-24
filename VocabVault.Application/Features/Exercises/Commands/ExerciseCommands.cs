using MediatR;
using VocabVault.Application.Features.Exercises.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Exercises.Commands;

/// <param name="Types">Một phần tử: phiên một dạng. Nhiều phần tử: trộn. Rỗng hoặc null: trộn mọi dạng được phép.</param>
public sealed record GenerateExerciseCommand(IReadOnlyList<string>? Types, Guid? TopicId, int Count = 10)
    : IRequest<Result<ExerciseSessionDto>>;

public sealed record AnswerQuestionCommand(Guid QuestionId, string? Answer, IReadOnlyList<PairDto>? Pairs, bool Skip)
    : IRequest<Result<AnswerResultDto>>;

public sealed record ReportQuestionCommand(Guid QuestionId) : IRequest<Result<AnswerResultDto>>;

public sealed record AbandonExerciseCommand(Guid SessionId) : IRequest<Result<ExerciseSessionSummaryDto>>;

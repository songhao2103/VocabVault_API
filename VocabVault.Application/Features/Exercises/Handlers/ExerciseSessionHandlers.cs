using MediatR;
using VocabVault.Application.Common.Pagination;
using VocabVault.Application.Features.Exercises.Commands;
using VocabVault.Application.Features.Exercises.Dtos;
using VocabVault.Application.Features.Exercises.Queries;
using VocabVault.Application.Features.Exercises.Types;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Exercises.Handlers;

internal sealed class AnswerQuestionHandler(
    IEnumerable<IExerciseType> exerciseTypes,
    IExerciseRepository exercises,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IPermissionService permissions,
    TimeProvider time)
    : IRequestHandler<AnswerQuestionCommand, Result<AnswerResultDto>>
{
    public async Task<Result<AnswerResultDto>> Handle(AnswerQuestionCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return ExerciseErrors.Unauthenticated;

        var snapshot = await exercises.GetOwnedDetailByQuestionIdAsync(request.QuestionId, userId, cancellationToken);
        var question = snapshot?.FindQuestion(request.QuestionId);
        if (snapshot is null || question is null) return ExerciseErrors.QuestionNotFound;
        if (ClosedReason(snapshot, question) is { } closed) return closed;

        var submitted = request.Skip
            ? new SubmittedAnswerDto(null, null, Skipped: true)
            : new SubmittedAnswerDto(request.Answer, request.Pairs, Skipped: false);

        // Chấm trước khi mở transaction: gọi AI có thể mất vài giây, không nên giữ khóa.
        var grade = await GradeAsync(question, submitted, userId, cancellationToken);
        if (grade.IsFailure) return grade.Error!;

        await unitOfWork.BeginTransactionAsync();
        var session = await exercises.GetOwnedForUpdateAsync(snapshot.Id, userId, cancellationToken);
        question = session?.FindQuestion(request.QuestionId);
        // Kiểm tra lại sau khi khóa: request khác có thể vừa trả lời câu này hoặc kết thúc phiên.
        var error = session is null || question is null
            ? ExerciseErrors.QuestionNotFound
            : ClosedReason(session, question);
        if (error is not null)
        {
            await unitOfWork.RollbackTransactionAsync();
            return error;
        }

        var utcNow = time.GetUtcNow().UtcDateTime;
        session!.Answer(
            question!,
            ExerciseJson.Serialize(submitted),
            grade.Value.IsCorrect,
            grade.Value.Score,
            grade.Value.Feedback is null ? null : ExerciseJson.Serialize(grade.Value.Feedback),
            grade.Value.WordResults,
            utcNow);
        await exercises.AddProgressAsync(
            userId, question!.Type,
            question.Words.Select(x => new WordProgressDelta(x.WordId, x.IsCorrect == true ? 1 : 0, x.IsCorrect == true ? 0 : 1)).ToArray(),
            utcNow, cancellationToken);
        await unitOfWork.CommitTransactionAsync();

        return new AnswerResultDto(ExerciseMappings.ToDto(question), ExerciseMappings.ToSummaryDto(session));
    }

    private async Task<Result<GradeResult>> GradeAsync(
        ExerciseQuestion question, SubmittedAnswerDto submitted, Guid userId, CancellationToken cancellationToken)
    {
        if (submitted.Skipped) return GradeResult.Of(false);

        var type = exerciseTypes.Single(x => x.Type == question.Type);
        if (type.RequiresAi && !await permissions.CanUseAiAsync(userId, cancellationToken))
            return ExerciseErrors.AiPermissionRequired;

        var input = new GradingInput(question.Content, ExerciseJson.Deserialize<AnswerKeyDto>(question.AnswerKey), submitted);
        return await type.GradeAsync(input, cancellationToken);
    }

    private static Error? ClosedReason(ExerciseSession session, ExerciseQuestion question)
        => session.CanAnswer(question) ? null
            : question.IsOpen ? ExerciseErrors.SessionClosed
            : ExerciseErrors.QuestionClosed;
}

internal sealed class ReportQuestionHandler(
    IExerciseRepository exercises, IUnitOfWork unitOfWork, ICurrentUserService currentUser, TimeProvider time)
    : IRequestHandler<ReportQuestionCommand, Result<AnswerResultDto>>
{
    public async Task<Result<AnswerResultDto>> Handle(ReportQuestionCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return ExerciseErrors.Unauthenticated;

        var snapshot = await exercises.GetOwnedDetailByQuestionIdAsync(request.QuestionId, userId, cancellationToken);
        if (snapshot is null) return ExerciseErrors.QuestionNotFound;

        await unitOfWork.BeginTransactionAsync();
        var session = await exercises.GetOwnedForUpdateAsync(snapshot.Id, userId, cancellationToken);
        var question = session?.FindQuestion(request.QuestionId);
        if (session is null || question is null)
        {
            await unitOfWork.RollbackTransactionAsync();
            return ExerciseErrors.QuestionNotFound;
        }

        // Báo lại lần nữa không làm gì thêm, để kết quả luyện từ không bị trừ hai lần.
        if (!question.IsReported)
        {
            var utcNow = time.GetUtcNow().UtcDateTime;
            session.Report(question, utcNow);
            if (question.AnsweredAt is not null)
                await exercises.AddProgressAsync(
                    userId, question.Type,
                    question.Words.Select(x => new WordProgressDelta(x.WordId, x.IsCorrect == true ? -1 : 0, x.IsCorrect == true ? 0 : -1)).ToArray(),
                    utcNow, cancellationToken);
        }
        await unitOfWork.CommitTransactionAsync();

        return new AnswerResultDto(ExerciseMappings.ToDto(question), ExerciseMappings.ToSummaryDto(session));
    }
}

internal sealed class AbandonExerciseHandler(IExerciseRepository exercises, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<AbandonExerciseCommand, Result<ExerciseSessionSummaryDto>>
{
    public async Task<Result<ExerciseSessionSummaryDto>> Handle(AbandonExerciseCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return ExerciseErrors.Unauthenticated;

        await unitOfWork.BeginTransactionAsync();
        var session = await exercises.GetOwnedForUpdateAsync(request.SessionId, userId, cancellationToken);
        var error = session is null ? ExerciseErrors.SessionNotFound
            : session.Status != ExerciseStatus.InProgress ? ExerciseErrors.SessionClosed
            : null;
        if (error is not null)
        {
            await unitOfWork.RollbackTransactionAsync();
            return error;
        }

        session!.Abandon();
        await unitOfWork.CommitTransactionAsync();
        return ExerciseMappings.ToSummaryDto(session);
    }
}

internal sealed class GetExerciseSessionsHandler(IExerciseRepository exercises, ICurrentUserService currentUser)
    : IRequestHandler<GetExerciseSessionsQuery, Result<PagedList<ExerciseSessionSummaryDto>>>
{
    public async Task<Result<PagedList<ExerciseSessionSummaryDto>>> Handle(
        GetExerciseSessionsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return ExerciseErrors.Unauthenticated;

        var page = await exercises.GetPagedAsync(
            new ExerciseSessionFilter(
                userId, request.PageIndex, request.PageSize,
                ExerciseTypes.Normalize(request.Type), ExerciseStatus.Normalize(request.Status)),
            cancellationToken);
        return page.Map(ExerciseMappings.ToSummaryDto);
    }
}

internal sealed class GetExerciseSessionByIdHandler(IExerciseRepository exercises, ICurrentUserService currentUser)
    : IRequestHandler<GetExerciseSessionByIdQuery, Result<ExerciseSessionDto>>
{
    public async Task<Result<ExerciseSessionDto>> Handle(GetExerciseSessionByIdQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return ExerciseErrors.Unauthenticated;

        var session = await exercises.GetOwnedDetailAsync(request.SessionId, userId, cancellationToken);
        return session is null ? ExerciseErrors.SessionNotFound : ExerciseMappings.ToDto(session);
    }
}

internal sealed class GetExerciseTypesHandler(
    IEnumerable<IExerciseType> exerciseTypes,
    IExerciseRepository exercises,
    ICurrentUserService currentUser,
    IPermissionService permissions)
    : IRequestHandler<GetExerciseTypesQuery, Result<IReadOnlyList<ExerciseTypeDto>>>
{
    public async Task<Result<IReadOnlyList<ExerciseTypeDto>>> Handle(
        GetExerciseTypesQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return ExerciseErrors.Unauthenticated;

        var canUseAi = await permissions.CanUseAiAsync(userId, cancellationToken);
        var result = new List<ExerciseTypeDto>();
        foreach (var type in exerciseTypes)
        {
            var available = await exercises.CountEligibleAsync(userId, request.TopicId, type.CanUse, cancellationToken);
            result.Add(new ExerciseTypeDto(type.Type, type.RequiresAi, canUseAi || !type.RequiresAi, available, type.MinWords));
        }

        return result;
    }
}

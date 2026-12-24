using System.Text.Encodings.Web;
using System.Text.Json;
using VocabVault.Application.Common.Authorization;
using VocabVault.Application.Features.Exercises.Dtos;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Exercises.Handlers;

internal static class ExerciseErrors
{
    public static readonly Error Unauthenticated =
        new("Auth.Unauthenticated", "Không xác định được người dùng hiện tại.", ErrorType.Unauthorized);

    // Dữ liệu của User khác cũng trả NotFound để không lộ sự tồn tại của bản ghi.
    public static readonly Error SessionNotFound =
        new("Exercise.SessionNotFound", "Không tìm thấy phiên bài tập.", ErrorType.NotFound);
    public static readonly Error QuestionNotFound =
        new("Exercise.QuestionNotFound", "Không tìm thấy câu hỏi.", ErrorType.NotFound);

    public static readonly Error SessionClosed =
        new("Exercise.SessionClosed", "Phiên bài tập đã kết thúc.", ErrorType.Conflict);
    public static readonly Error QuestionClosed =
        new("Exercise.QuestionClosed", "Câu hỏi đã được trả lời hoặc đã bị báo lỗi.", ErrorType.Conflict);

    public static readonly Error NotEnoughWords =
        new("Exercise.NotEnoughWords", "Sổ từ chưa có đủ từ phù hợp để sinh dạng bài này.");
    public static readonly Error AiPermissionRequired =
        new("Exercise.AiPermissionRequired", "Bạn cần quyền sử dụng AI để làm dạng bài này.", ErrorType.Forbidden);

    public static Error InvalidAnswer(string message) => new("Exercise.InvalidAnswer", message, ErrorType.Validation);
}

internal static class ExerciseJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // Serialize theo kiểu runtime vì Content có kiểu khác nhau ở từng dạng bài.
    public static string Serialize(object value) => JsonSerializer.Serialize(value, value.GetType(), Options);

    public static T Deserialize<T>(string json)
        => JsonSerializer.Deserialize<T>(json, Options) ?? throw new InvalidOperationException($"JSON {typeof(T).Name} rỗng.");
}

internal static class ExercisePermissions
{
    public static async Task<bool> CanUseAiAsync(
        this IPermissionService permissions, Guid userId, CancellationToken cancellationToken)
        => (await permissions.GetPermissionsAsync(userId, cancellationToken)).Contains(PermissionCodes.AiAssistant.Use);
}

internal static class ExerciseMappings
{
    public static ExerciseSessionSummaryDto ToSummaryDto(ExerciseSession x)
        => new(x.Id, x.Mode, x.Type, x.TopicId, x.Status, x.RequestedCount, x.TotalQuestions,
            x.AnsweredCount, x.CorrectCount, x.ReportedCount, x.CreatedAt, x.CompletedAt);

    public static ExerciseSessionDto ToDto(ExerciseSession x)
        => new(ToSummaryDto(x), x.Questions.OrderBy(q => q.QuestionOrder).Select(ToDto).ToArray());

    /// <summary>Đáp án chỉ xuất hiện trong Result, tức là sau khi câu đã đóng.</summary>
    public static ExerciseQuestionDto ToDto(ExerciseQuestion x)
        => new(x.Id, x.QuestionOrder, x.Type, x.Source,
            ExerciseJson.Deserialize<JsonElement>(x.Content),
            x.IsOpen ? null : ToResultDto(x));

    private static ExerciseResultDto ToResultDto(ExerciseQuestion x)
        => new(
            x.IsCorrect,
            x.Score,
            x.IsReported,
            x.SubmittedAnswer is null ? null : ExerciseJson.Deserialize<SubmittedAnswerDto>(x.SubmittedAnswer),
            ExerciseJson.Deserialize<AnswerKeyDto>(x.AnswerKey),
            x.Feedback is null ? null : ExerciseJson.Deserialize<ExerciseFeedbackDto>(x.Feedback),
            x.Words.Select(w => w.WordId).ToArray(),
            x.AnsweredAt);
}

/// <summary>Xếp thứ tự ưu tiên ôn: từ hay sai, chưa ôn hoặc lâu chưa ôn đứng trước.</summary>
internal static class WordPicker
{
    private const double NewWordPriority = 1.5;
    private const double DaysToFullPriority = 14;

    // Chọn ngẫu nhiên trong nhóm lớn gấp ngần này lần số cần lấy, để các lần làm bài không giống hệt nhau.
    private const int PoolFactor = 3;

    /// <summary>Danh sách mọi ứng viên; nhóm ưu tiên cao (đã xáo trộn) đứng trước, phần còn lại theo ưu tiên giảm dần.</summary>
    public static IReadOnlyList<Guid> Rank(IReadOnlyList<WordCandidate> candidates, int needed, DateTime utcNow)
    {
        var ids = candidates
            .OrderByDescending(x => Priority(x, utcNow))
            .ThenBy(_ => Random.Shared.Next())
            .Select(x => x.WordId)
            .ToArray();
        Random.Shared.Shuffle(ids.AsSpan(0, Math.Min(ids.Length, needed * PoolFactor)));
        return ids;
    }

    private static double Priority(WordCandidate x, DateTime utcNow)
    {
        if (x.LastPracticedAt is not { } last) return NewWordPriority;
        // Làm mượt (+1/+2) để một lần đúng hoặc sai duy nhất không quyết định tất cả.
        var wrongRate = (x.WrongCount + 1d) / (x.CorrectCount + x.WrongCount + 2d);
        var staleness = Math.Clamp((utcNow - last).TotalDays / DaysToFullPriority, 0, 1);
        return wrongRate + staleness;
    }
}

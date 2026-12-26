using System.Text.Json.Serialization;
using VocabVault.Application.Features.AiAssistant.Handlers;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;

namespace VocabVault.Application.Features.Vocabulary.Handlers;

/// <summary>Schema JSON mà AI phải trả về. Strict để schema là "integer" thuần, không phải "string | integer".</summary>
internal sealed record WordPopularityRating(
    [property: JsonNumberHandling(JsonNumberHandling.Strict)] int Popularity);

/// <summary>Hỏi AI độ phổ biến của từ. Chỉ là thông tin phụ nên không bao giờ làm hỏng việc lưu từ.</summary>
internal static class WordPopularityRater
{
    // Ngắn hơn nhiều so với timeout + retry của AI client để người dùng không phải chờ lâu khi lưu từ.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(8);

    private static readonly string SystemPrompt = $"""
        {AiAssistantPrompts.CommonRules}
        Task: rate how common an English word or phrase is in modern everyday English (spoken and written).
        - popularity: an integer from {WordPopularity.Min} to {WordPopularity.Max}:
          5 = very common, among the first words learners meet (e.g. "go", "house")
          4 = common in daily conversation and general texts (e.g. "improve", "journey")
          3 = fairly common, mostly in news, work or study (e.g. "allocate", "reluctant")
          2 = uncommon, literary or specialised (e.g. "ubiquitous", "peruse")
          1 = rare, archaic or highly technical (e.g. "defenestrate")
        - Rate the word in its most common sense. Rate a phrase as a whole, not its individual words.
        """;

    /// <returns>Độ phổ biến, hoặc null nếu AI lỗi, quá thời gian hoặc trả về giá trị ngoài thang.</returns>
    public static async Task<int?> RateAsync(IAiTextGenerator ai, string text, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            var result = await ai.GenerateJsonAsync<WordPopularityRating>(
                new AiPrompt(SystemPrompt, AiAssistantPrompts.ToJson(new { text }), Temperature: 0), timeout.Token);
            return result.IsSuccess && WordPopularity.IsValid(result.Value.Popularity) ? result.Value.Popularity : null;
        }
        catch (Exception) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }
}

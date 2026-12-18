using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Infrastructure.Ai.Gemini;

/// <summary>Implementation <see cref="IAiTextGenerator"/> gọi Gemini generateContent với structured JSON output.</summary>
internal sealed class GeminiTextGenerator(
    HttpClient httpClient,
    IOptionsMonitor<GeminiOptions> options,
    ILogger<GeminiTextGenerator> logger) : IAiTextGenerator
{
    private const string ApiKeyHeader = "x-goog-api-key";
    private const int MaxLoggedErrorBodyLength = 1000;

    private static readonly JsonSerializerOptions WireOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    // finishReason khiến kết quả bị chặn bởi bộ lọc nội dung.
    private static readonly HashSet<string> BlockedFinishReasons =
        ["SAFETY", "RECITATION", "BLOCKLIST", "PROHIBITED_CONTENT", "SPII", "LANGUAGE"];

    public async Task<Result<T>> GenerateJsonAsync<T>(AiPrompt prompt, CancellationToken cancellationToken = default)
    {
        var settings = options.CurrentValue;
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            logger.LogError("Gemini API key chưa được cấu hình (section {Section}).", GeminiOptions.SectionName);
            return AiErrors.NotConfigured;
        }

        var body = new GeminiGenerateContentRequest(
            Contents: [new GeminiContent("user", [new GeminiPart(prompt.UserMessage)])],
            SystemInstruction: new GeminiContent(null, [new GeminiPart(prompt.SystemInstruction)]),
            GenerationConfig: new GeminiGenerationConfig(
                Temperature: prompt.Temperature ?? settings.Temperature,
                MaxOutputTokens: settings.MaxOutputTokens > 0 ? settings.MaxOutputTokens : null,
                ResponseMimeType: "application/json",
                ResponseJsonSchema: AiJsonSchema.For<T>(),
                ThinkingConfig: string.IsNullOrWhiteSpace(settings.ThinkingLevel)
                    ? null
                    : new GeminiThinkingConfig(settings.ThinkingLevel)));

        var url = $"{settings.BaseUrl.TrimEnd('/')}/models/{Uri.EscapeDataString(settings.Model)}:generateContent";

        var response = await SendWithRetryAsync(url, body, settings, cancellationToken);
        if (response.IsFailure) return response.Error!;

        return ParseResult<T>(response.Value, settings.Model);
    }

    private async Task<Result<GeminiGenerateContentResponse>> SendWithRetryAsync(
        string url, GeminiGenerateContentRequest body, GeminiOptions settings, CancellationToken cancellationToken)
    {
        var maxRetries = Math.Max(0, settings.MaxRetries);

        for (var attempt = 0; ; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = JsonContent.Create(body, options: WireOptions)
                };
                request.Headers.Add(ApiKeyHeader, settings.ApiKey);

                using var response = await httpClient.SendAsync(request, cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    var payload = await response.Content.ReadFromJsonAsync<GeminiGenerateContentResponse>(WireOptions, cancellationToken);
                    return payload is null ? AiErrors.InvalidResponse : payload;
                }

                var errorBody = await ReadErrorBodyAsync(response, cancellationToken);

                if (IsTransient(response.StatusCode) && attempt < maxRetries)
                {
                    logger.LogWarning("Gemini lỗi tạm thời {StatusCode} (lần {Attempt}), thử lại.", (int)response.StatusCode, attempt + 1);
                    await DelayBeforeRetryAsync(attempt, cancellationToken);
                    continue;
                }

                return MapHttpError(response.StatusCode, errorBody, settings.Model);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                // TaskCanceledException khi cancellationToken chưa bị hủy nghĩa là HttpClient timeout.
                if (attempt < maxRetries)
                {
                    logger.LogWarning(ex, "Không gọi được Gemini (lần {Attempt}), thử lại.", attempt + 1);
                    await DelayBeforeRetryAsync(attempt, cancellationToken);
                    continue;
                }

                logger.LogError(ex, "Không gọi được Gemini sau {Attempts} lần.", attempt + 1);
                return AiErrors.Unavailable;
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Không đọc được response của Gemini.");
                return AiErrors.InvalidResponse;
            }
        }
    }

    private Result<T> ParseResult<T>(GeminiGenerateContentResponse response, string model)
    {
        if (response.UsageMetadata is { } usage)
        {
            logger.LogInformation(
                "Gemini {Model} ({ModelVersion}) dùng {PromptTokens} prompt + {OutputTokens} output + {ThoughtTokens} thinking tokens.",
                model, response.ModelVersion, usage.PromptTokenCount, usage.CandidatesTokenCount, usage.ThoughtsTokenCount);
        }

        if (!string.IsNullOrEmpty(response.PromptFeedback?.BlockReason))
        {
            logger.LogWarning("Gemini chặn prompt: {BlockReason}.", response.PromptFeedback.BlockReason);
            return AiErrors.ContentBlocked;
        }

        var candidate = response.Candidates?.FirstOrDefault();
        if (candidate is null)
        {
            logger.LogWarning("Gemini không trả về candidate nào.");
            return AiErrors.InvalidResponse;
        }

        if (candidate.FinishReason is { } reason && BlockedFinishReasons.Contains(reason))
        {
            logger.LogWarning("Gemini dừng sinh kết quả vì {FinishReason}.", reason);
            return AiErrors.ContentBlocked;
        }

        if (candidate.FinishReason == "MAX_TOKENS")
        {
            logger.LogWarning("Gemini bị cắt kết quả do MAX_TOKENS; cân nhắc tăng Ai:Gemini:MaxOutputTokens.");
            return AiErrors.InvalidResponse;
        }

        var text = string.Concat((candidate.Content?.Parts ?? [])
            .Where(x => x.Thought != true)
            .Select(x => x.Text));

        if (string.IsNullOrWhiteSpace(text))
        {
            logger.LogWarning("Gemini trả về nội dung rỗng (finishReason {FinishReason}).", candidate.FinishReason);
            return AiErrors.InvalidResponse;
        }

        try
        {
            var value = JsonSerializer.Deserialize<T>(text, AiJsonSchema.SerializerOptions);
            if (value is not null) return value;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Kết quả Gemini không khớp schema {Type}.", typeof(T).Name);
            return AiErrors.InvalidResponse;
        }

        logger.LogWarning("Kết quả Gemini là null cho schema {Type}.", typeof(T).Name);
        return AiErrors.InvalidResponse;
    }

    private Error MapHttpError(HttpStatusCode statusCode, string errorBody, string model)
    {
        if (statusCode == HttpStatusCode.TooManyRequests)
        {
            logger.LogWarning("Gemini vượt hạn mức (429): {ErrorBody}", errorBody);
            return AiErrors.RateLimited;
        }

        // 400/401/403/404 thường do API key sai, model id không tồn tại hoặc schema không hợp lệ: lỗi cấu hình phía server.
        logger.LogError("Gemini trả lỗi {StatusCode} cho model {Model}: {ErrorBody}", (int)statusCode, model, errorBody);
        return AiErrors.Unavailable;
    }

    private static bool IsTransient(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.InternalServerError
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;

    private static Task DelayBeforeRetryAsync(int attempt, CancellationToken cancellationToken) =>
        Task.Delay(TimeSpan.FromMilliseconds(500 * Math.Pow(2, attempt)), cancellationToken);

    private static async Task<string> ReadErrorBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (body.Length <= MaxLoggedErrorBodyLength) return body;

        return new StringBuilder(body, 0, MaxLoggedErrorBodyLength, MaxLoggedErrorBodyLength + 3).Append("...").ToString();
    }
}

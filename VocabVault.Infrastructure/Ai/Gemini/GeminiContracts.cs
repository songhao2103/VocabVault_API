using System.Text.Json.Nodes;

namespace VocabVault.Infrastructure.Ai.Gemini;

// Wire format của Gemini REST API: POST {BaseUrl}/models/{model}:generateContent
// Tham khảo: https://ai.google.dev/api/generate-content

internal sealed record GeminiGenerateContentRequest(
    IReadOnlyList<GeminiContent> Contents,
    GeminiContent? SystemInstruction,
    GeminiGenerationConfig GenerationConfig);

internal sealed record GeminiContent(string? Role, IReadOnlyList<GeminiPart> Parts);

internal sealed record GeminiPart(string? Text, bool? Thought = null);

internal sealed record GeminiGenerationConfig(
    double? Temperature,
    int? MaxOutputTokens,
    string ResponseMimeType,
    JsonNode ResponseJsonSchema,
    GeminiThinkingConfig? ThinkingConfig);

internal sealed record GeminiThinkingConfig(string ThinkingLevel);

internal sealed record GeminiGenerateContentResponse(
    IReadOnlyList<GeminiCandidate>? Candidates,
    GeminiPromptFeedback? PromptFeedback,
    GeminiUsageMetadata? UsageMetadata,
    string? ModelVersion);

internal sealed record GeminiCandidate(GeminiContent? Content, string? FinishReason);

internal sealed record GeminiPromptFeedback(string? BlockReason);

internal sealed record GeminiUsageMetadata(int? PromptTokenCount, int? CandidatesTokenCount, int? ThoughtsTokenCount, int? TotalTokenCount);

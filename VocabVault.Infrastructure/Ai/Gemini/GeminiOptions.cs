namespace VocabVault.Infrastructure.Ai.Gemini;

/// <summary>
/// Cấu hình Google Gemini (section "Ai:Gemini").
/// Đổi model chỉ cần sửa <see cref="Model"/> trong cấu hình, không cần sửa code.
/// API key không commit vào source: đặt bằng user-secrets hoặc biến môi trường <c>Ai__Gemini__ApiKey</c>.
/// </summary>
public sealed class GeminiOptions
{
    public const string SectionName = "Ai:Gemini";

    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Model id, ví dụ "gemini-3.5-flash-lite" (xem https://ai.google.dev/gemini-api/docs/models).</summary>
    public string Model { get; set; } = "gemini-3.5-flash-lite";

    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta";

    public double Temperature { get; set; } = 0.2;

    /// <summary>Giới hạn token đầu ra (với model có thinking, gồm cả token thinking).</summary>
    public int MaxOutputTokens { get; set; } = 4096;

    /// <summary>
    /// Mức "thinking" cho các model hỗ trợ (ví dụ "minimal", "low", "medium", "high").
    /// Để trống để không gửi tham số này và dùng mặc định của model.
    /// </summary>
    public string? ThinkingLevel { get; set; }

    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>Số lần thử lại khi Gemini lỗi tạm thời (5xx, timeout). Không thử lại khi bị giới hạn quota (429).</summary>
    public int MaxRetries { get; set; } = 2;
}

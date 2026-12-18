using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Interfaces;

/// <summary>
/// Abstraction cho mô hình AI sinh văn bản có cấu trúc (JSON).
/// Application chỉ phụ thuộc interface này: đổi model chỉ cần đổi cấu hình,
/// đổi nhà cung cấp (Gemini, OpenAI, ...) chỉ cần thêm implementation ở Infrastructure và đổi đăng ký DI.
/// </summary>
public interface IAiTextGenerator
{
    /// <summary>
    /// Gửi prompt tới AI và yêu cầu trả về JSON đúng schema của <typeparamref name="T"/>
    /// (schema được implementation sinh tự động từ kiểu <typeparamref name="T"/>).
    /// Lỗi từ nhà cung cấp AI được trả về dưới dạng <see cref="Error"/> (xem <see cref="AiErrors"/>), không ném exception.
    /// </summary>
    Task<Result<T>> GenerateJsonAsync<T>(AiPrompt prompt, CancellationToken cancellationToken = default);
}

/// <param name="SystemInstruction">Chỉ dẫn hệ thống: vai trò, quy tắc và định dạng kết quả.</param>
/// <param name="UserMessage">Dữ liệu đầu vào của người dùng.</param>
/// <param name="Temperature">Ghi đè temperature mặc định trong cấu hình; null = dùng mặc định.</param>
public sealed record AiPrompt(string SystemInstruction, string UserMessage, double? Temperature = null);

public static class AiErrors
{
    public static readonly Error NotConfigured =
        new("Ai.NotConfigured", "Dịch vụ AI chưa được cấu hình.", ErrorType.ServiceUnavailable);

    public static readonly Error RateLimited =
        new("Ai.RateLimited", "Dịch vụ AI đang vượt hạn mức sử dụng, vui lòng thử lại sau.", ErrorType.TooManyRequests);

    public static readonly Error Unavailable =
        new("Ai.Unavailable", "Dịch vụ AI tạm thời không khả dụng, vui lòng thử lại sau.", ErrorType.ServiceUnavailable);

    public static readonly Error InvalidResponse =
        new("Ai.InvalidResponse", "AI trả về kết quả không hợp lệ, vui lòng thử lại.", ErrorType.ServiceUnavailable);

    public static readonly Error ContentBlocked =
        new("Ai.ContentBlocked", "Nội dung bị bộ lọc an toàn của AI từ chối xử lý.", ErrorType.Failure);
}

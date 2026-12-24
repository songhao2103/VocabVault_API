namespace VocabVault.Infrastructure.Audio;

/// <summary>Cấu hình audio phát âm dùng chung (section "Audio").</summary>
public sealed class AudioOptions
{
    public const string SectionName = "Audio";

    /// <summary>Đường dẫn public phục vụ file audio.</summary>
    public const string RequestPath = "/media/audio";

    /// <summary>
    /// Bật tác vụ nền tải audio. Chỉ bật trên server giữ file: nếu bật ở máy khác dùng chung DB,
    /// DB sẽ báo Ready trong khi server không có file.
    /// </summary>
    public bool WorkerEnabled { get; set; }

    /// <summary>Thư mục lưu file; đường dẫn tương đối được tính từ content root.</summary>
    public string StoragePath { get; set; } = "./media/audio";

    /// <summary>URL tuyệt đối trỏ tới <see cref="RequestPath"/>. Để trống thì API không trả audio dùng chung.</summary>
    public string PublicBaseUrl { get; set; } = string.Empty;

    /// <summary>Wikimedia yêu cầu User-Agent có tên ứng dụng và thông tin liên hệ.</summary>
    public string UserAgent { get; set; } = string.Empty;

    public int PollIntervalSeconds { get; set; } = 10;
    public int BatchSize { get; set; } = 5;
    public int TimeoutSeconds { get; set; } = 20;

    public bool IsValid()
        => !string.IsNullOrWhiteSpace(StoragePath)
           && PollIntervalSeconds > 0 && BatchSize > 0 && TimeoutSeconds > 0
           && (string.IsNullOrWhiteSpace(PublicBaseUrl) || IsHttpUrl(PublicBaseUrl))
           && (!WorkerEnabled || (IsHttpUrl(PublicBaseUrl) && !string.IsNullOrWhiteSpace(UserAgent)));

    private static bool IsHttpUrl(string value)
        => Uri.TryCreate(value, UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}

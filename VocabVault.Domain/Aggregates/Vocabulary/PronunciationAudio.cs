using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Vocabulary;

/// <summary>
/// File audio dùng chung cho mọi User, xác định bởi (NormalizedText, Accent).
/// Bảng này đồng thời là hàng đợi: tác vụ nền xử lý các dòng có NextAttemptAt đã đến hạn.
/// </summary>
public class PronunciationAudio : AuditableEntity<Guid>
{
    public const int LastErrorMaxLength = 500;
    public const int AuthorMaxLength = 300;

    private static readonly TimeSpan NotFoundRetryDelay = TimeSpan.FromDays(30);

    private static readonly TimeSpan[] FailureRetryDelays =
    [
        TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10), TimeSpan.FromHours(1),
        TimeSpan.FromHours(6), TimeSpan.FromHours(24)
    ];

    public string NormalizedText { get; private set; } = string.Empty;
    public string Accent { get; private set; } = string.Empty;
    public string Status { get; private set; } = PronunciationAudioStatus.Pending;
    public string? StorageKey { get; private set; }
    public string? SourceUrl { get; private set; }
    public string? Author { get; private set; }
    public string? License { get; private set; }
    public string? LicenseUrl { get; private set; }
    public int Attempts { get; private set; }

    /// <summary>Thời điểm xử lý tiếp theo; null nghĩa là không cần xử lý nữa.</summary>
    public DateTime? NextAttemptAt { get; private set; }
    public string? LastError { get; private set; }

    private PronunciationAudio() { }

    public static string NormalizeText(string text) => VocabularyText.Normalize(text).ToLowerInvariant();

    public void MarkReady(string storageKey, string sourceUrl, string? author, string license, string? licenseUrl)
    {
        StorageKey = VocabularyText.Require(storageKey, nameof(storageKey));
        SourceUrl = VocabularyText.Require(sourceUrl, nameof(sourceUrl));
        License = VocabularyText.Require(license, nameof(license));
        Author = Truncate(VocabularyText.NormalizeOptional(author), AuthorMaxLength);
        LicenseUrl = VocabularyText.NormalizeOptional(licenseUrl);
        Status = PronunciationAudioStatus.Ready;
        Attempts++;
        NextAttemptAt = null;
        LastError = null;
    }

    /// <summary>Nguồn không có audio; thử lại sau vì nguồn có thể được bổ sung.</summary>
    public void MarkNotFound(DateTime utcNow)
    {
        Status = PronunciationAudioStatus.NotFound;
        Attempts++;
        NextAttemptAt = utcNow + NotFoundRetryDelay;
        LastError = null;
    }

    /// <summary>Không tự động lấy audio cho từ này (vd: từ viết giống nhưng đọc khác).</summary>
    public void MarkSkipped(string reason)
    {
        Status = PronunciationAudioStatus.Skipped;
        NextAttemptAt = null;
        LastError = Truncate(reason, LastErrorMaxLength);
    }

    /// <summary>Lỗi tạm thời (mạng, 429, 5xx, ổ đĩa); thử lại với khoảng chờ tăng dần.</summary>
    public void MarkFailed(string error, DateTime utcNow)
    {
        Status = PronunciationAudioStatus.Failed;
        NextAttemptAt = utcNow + FailureRetryDelays[Math.Min(Attempts, FailureRetryDelays.Length - 1)];
        Attempts++;
        LastError = Truncate(error, LastErrorMaxLength);
    }

    private static string? Truncate(string? value, int maxLength)
        => value is null || value.Length <= maxLength ? value : value[..maxLength];
}

public static class PronunciationAudioStatus
{
    public const string Pending = "Pending";
    public const string Ready = "Ready";
    public const string NotFound = "NotFound";
    public const string Failed = "Failed";
    public const string Skipped = "Skipped";
}

/// <summary>
/// Từ viết giống nhau nhưng đọc khác tùy nghĩa hoặc dạng (read /riːd/ - /red/). Audio dùng chung chỉ
/// xác định theo chữ viết nên không thể chọn đúng cách đọc cho các từ này.
/// </summary>
public static class Heteronyms
{
    private static readonly HashSet<string> Words = new(StringComparer.OrdinalIgnoreCase)
    {
        "absent", "abuse", "alternate", "attribute", "bass", "bow", "close", "combine", "compact", "conduct",
        "conflict", "console", "content", "contest", "contract", "contrast", "converse", "convert", "convict",
        "decrease", "defect", "delegate", "desert", "deliberate", "dove", "estimate", "excuse", "export",
        "extract", "graduate", "house", "import", "impact", "increase", "insult", "intimate", "invalid", "lead",
        "live", "lives", "minute", "moderate", "object", "perfect", "permit", "present", "produce", "progress",
        "project", "protest", "read", "rebel", "record", "refuse", "reject", "resume", "row", "separate", "sow",
        "subject", "suspect", "tear", "tears", "transfer", "transport", "upset", "use", "used", "wind", "winds",
        "wound"
    };

    public static bool Contains(string text) => Words.Contains(text);
}

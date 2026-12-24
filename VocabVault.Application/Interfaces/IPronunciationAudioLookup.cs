namespace VocabVault.Application.Interfaces;

/// <summary>Tra cứu file audio phát âm dùng chung do hệ thống tải về.</summary>
public interface IPronunciationAudioLookup
{
    /// <summary>Trả về audio đã sẵn sàng cho các khóa yêu cầu; khóa chưa có audio thì không xuất hiện trong kết quả.</summary>
    Task<IReadOnlyDictionary<PronunciationAudioKey, SharedPronunciationAudio>> GetReadyAsync(
        IReadOnlyCollection<PronunciationAudioKey> keys, CancellationToken cancellationToken = default);

    /// <summary>True nếu URL do hệ thống sinh ra (FE gửi lại nguyên giá trị đã nhận), không phải link User tự nhập.</summary>
    bool IsSharedAudioUrl(string? url);
}

/// <param name="NormalizedText">Chữ viết đã chuẩn hóa bằng PronunciationAudio.NormalizeText.</param>
public sealed record PronunciationAudioKey(string NormalizedText, string Accent);

public sealed record SharedPronunciationAudio(
    string Url, string SourceUrl, string? Author, string License, string? LicenseUrl);

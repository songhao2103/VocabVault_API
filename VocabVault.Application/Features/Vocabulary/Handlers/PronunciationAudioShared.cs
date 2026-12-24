using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;

namespace VocabVault.Application.Features.Vocabulary.Handlers;

internal static class PronunciationAudioExtensions
{
    /// <summary>Điền audio dùng chung vào các phát âm chưa có AudioUrl riêng, bằng một truy vấn cho toàn bộ forms.</summary>
    public static async Task<IReadOnlyCollection<WordFormDto>> WithSharedAudioAsync(
        this IPronunciationAudioLookup audio, IReadOnlyCollection<WordFormDto> forms, CancellationToken cancellationToken)
    {
        var keys = forms
            .SelectMany(form => form.Pronunciations
                .Where(x => x.AudioUrl is null)
                .Select(x => KeyOf(form.FormText, x.Accent)))
            .Distinct()
            .ToArray();
        if (keys.Length == 0) return forms;

        var ready = await audio.GetReadyAsync(keys, cancellationToken);
        if (ready.Count == 0) return forms;

        return forms
            .Select(form => form with
            {
                Pronunciations = form.Pronunciations
                    .Select(x => x.AudioUrl is null && ready.TryGetValue(KeyOf(form.FormText, x.Accent), out var shared)
                        ? Apply(x, shared)
                        : x)
                    .ToArray()
            })
            .ToArray();
    }

    public static async Task<WordPronunciationDto> WithSharedAudioAsync(
        this IPronunciationAudioLookup audio, WordPronunciationDto pronunciation, string formText, CancellationToken cancellationToken)
    {
        if (pronunciation.AudioUrl is not null) return pronunciation;

        var key = KeyOf(formText, pronunciation.Accent);
        var ready = await audio.GetReadyAsync([key], cancellationToken);
        return ready.TryGetValue(key, out var shared) ? Apply(pronunciation, shared) : pronunciation;
    }

    /// <summary>
    /// FE có thể gửi lại AudioUrl do hệ thống sinh khi lưu form chỉnh sửa. Không lưu giá trị đó như link riêng của User,
    /// để phát âm tiếp tục dùng audio dùng chung.
    /// </summary>
    public static (string? AudioUrl, string? AudioSource) DiscardSharedAudio(
        this IPronunciationAudioLookup audio, string? audioUrl, string? audioSource)
        => audio.IsSharedAudioUrl(audioUrl) ? (null, null) : (audioUrl, audioSource);

    private static PronunciationAudioKey KeyOf(string formText, string accent)
        => new(PronunciationAudio.NormalizeText(formText), accent);

    private static WordPronunciationDto Apply(WordPronunciationDto x, SharedPronunciationAudio shared)
        => x with
        {
            AudioUrl = shared.Url,
            AudioSource = AudioSource.ExternalApi,
            AudioAttribution = new AudioAttributionDto(shared.Author, shared.License, shared.LicenseUrl, shared.SourceUrl)
        };
}

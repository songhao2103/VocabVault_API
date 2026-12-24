using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence;

namespace VocabVault.Infrastructure.Audio;

internal sealed class PronunciationAudioLookup(ApplicationDbContext context, IOptions<AudioOptions> options)
    : IPronunciationAudioLookup
{
    private readonly string? _baseUrl = string.IsNullOrWhiteSpace(options.Value.PublicBaseUrl)
        ? null
        : options.Value.PublicBaseUrl.Trim().TrimEnd('/') + "/";

    public async Task<IReadOnlyDictionary<PronunciationAudioKey, SharedPronunciationAudio>> GetReadyAsync(
        IReadOnlyCollection<PronunciationAudioKey> keys, CancellationToken cancellationToken = default)
    {
        if (_baseUrl is null || keys.Count == 0)
            return new Dictionary<PronunciationAudioKey, SharedPronunciationAudio>();

        var texts = keys.Select(x => x.NormalizedText).Distinct().ToArray();
        var rows = await context.PronunciationAudios
            .AsNoTracking()
            .Where(x => x.Status == PronunciationAudioStatus.Ready && texts.Contains(x.NormalizedText))
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            x => new PronunciationAudioKey(x.NormalizedText, x.Accent),
            x => new SharedPronunciationAudio(_baseUrl + x.StorageKey, x.SourceUrl!, x.Author, x.License!, x.LicenseUrl));
    }

    public bool IsSharedAudioUrl(string? url)
        => _baseUrl is not null && url is not null && url.Trim().StartsWith(_baseUrl, StringComparison.OrdinalIgnoreCase);
}

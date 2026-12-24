using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence;

namespace VocabVault.Infrastructure.Audio;

/// <summary>Xử lý một lượt hàng đợi audio. Tách khỏi worker để có thể gọi từ bộ lập lịch khác.</summary>
internal sealed class PronunciationAudioProcessor(
    ApplicationDbContext context,
    WikimediaAudioSource source,
    IAudioStorage storage,
    IOptions<AudioOptions> options,
    TimeProvider time,
    ILogger<PronunciationAudioProcessor> logger)
{
    /// <summary>Trả về false khi nguồn báo quá tải (429), để bên gọi tạm nghỉ trước lượt kế tiếp.</summary>
    public async Task<bool> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        await EnqueueMissingAsync(cancellationToken);

        var now = UtcNow;
        var batch = await context.PronunciationAudios
            .Where(x => x.NextAttemptAt != null && x.NextAttemptAt <= now)
            .OrderBy(x => x.NextAttemptAt)
            .Take(options.Value.BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var audio in batch)
        {
            var rateLimited = await ProcessAsync(audio, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
            if (rateLimited) return false;
        }

        return true;
    }

    /// <summary>
    /// Đưa vào hàng đợi mọi cặp (chữ viết, giọng) chưa có audio. Nhờ quét từ dữ liệu hiện có nên từ cũ, từ mới
    /// và từ vừa sửa đều được xử lý mà handler tạo/sửa từ không cần biết tới audio.
    /// </summary>
    private Task<int> EnqueueMissingAsync(CancellationToken cancellationToken)
        => context.Database.ExecuteSqlAsync(
            $"""
             INSERT INTO pronunciation_audios
                 ("Id", "NormalizedText", "Accent", "Status", "Attempts", "NextAttemptAt", "CreatedAt")
             SELECT gen_random_uuid(), missing.text, missing.accent, {PronunciationAudioStatus.Pending}, 0, now(), now()
             FROM (
                 SELECT DISTINCT lower(f."FormText") AS text, p."Accent" AS accent
                 FROM word_pronunciations p
                 JOIN word_forms f ON f."Id" = p."WordFormId"
                 JOIN words w ON w."Id" = f."WordId"
                 WHERE w."IsDeleted" = 0
                   AND p."AudioUrl" IS NULL
                   AND NOT EXISTS (
                       SELECT 1 FROM pronunciation_audios a
                       WHERE a."NormalizedText" = lower(f."FormText") AND a."Accent" = p."Accent")
             ) missing
             ON CONFLICT ("NormalizedText", "Accent") DO NOTHING
             """,
            cancellationToken);

    private async Task<bool> ProcessAsync(PronunciationAudio audio, CancellationToken cancellationToken)
    {
        if (Heteronyms.Contains(audio.NormalizedText))
        {
            audio.MarkSkipped("Từ có nhiều cách đọc.");
            return false;
        }

        try
        {
            var downloaded = await source.DownloadAsync(audio.NormalizedText, audio.Accent, cancellationToken);
            if (downloaded is null)
            {
                audio.MarkNotFound(UtcNow);
                return false;
            }

            var key = StorageKeyOf(audio);
            await storage.SaveAsync(key, downloaded.Content, cancellationToken);
            audio.MarkReady(key, downloaded.SourceUrl, downloaded.Author, downloaded.License, downloaded.LicenseUrl);
            logger.LogInformation("Đã tải audio {Text} ({Accent}).", audio.NormalizedText, audio.Accent);
            return false;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Lỗi của một từ không được chặn các từ còn lại; trạng thái Failed sẽ được thử lại.
            audio.MarkFailed(ex.Message, UtcNow);
            logger.LogWarning(ex, "Không tải được audio {Text} ({Accent}), lần {Attempts}.",
                audio.NormalizedText, audio.Accent, audio.Attempts);
            return ex is HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests };
        }
    }

    private DateTime UtcNow => time.GetUtcNow().UtcDateTime;

    /// <summary>Tên file là hash để luôn an toàn với hệ thống file và URL.</summary>
    private static string StorageKeyOf(PronunciationAudio audio)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(audio.NormalizedText)));
        return $"en/{audio.Accent.ToLowerInvariant()}/{hash[..32]}.mp3";
    }
}

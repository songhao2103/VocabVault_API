using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace VocabVault.Infrastructure.Audio;

internal sealed class PronunciationAudioWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<AudioOptions> options,
    ILogger<PronunciationAudioWorker> logger) : BackgroundService
{
    private static readonly TimeSpan RateLimitedDelay = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.WorkerEnabled)
        {
            logger.LogInformation("Tác vụ tải audio phát âm đang tắt (Audio:WorkerEnabled = false).");
            return;
        }

        var interval = TimeSpan.FromSeconds(options.Value.PollIntervalSeconds);
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = interval;
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<PronunciationAudioProcessor>();
                if (!await processor.ProcessBatchAsync(stoppingToken)) delay = RateLimitedDelay;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Lỗi khi xử lý hàng đợi audio phát âm.");
            }

            await Task.Delay(delay, stoppingToken);
        }
    }
}

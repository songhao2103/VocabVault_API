using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VocabVault.Application.Interfaces;

namespace VocabVault.Infrastructure.Audio;

public static class AudioDependencyInjection
{
    public static IServiceCollection AddPronunciationAudio(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AudioOptions>()
            .Bind(configuration.GetSection(AudioOptions.SectionName))
            .Validate(settings => settings.IsValid(),
                "Audio configuration is invalid. PublicBaseUrl and UserAgent are required when WorkerEnabled is true.")
            .ValidateOnStart();

        services.AddHttpClient<WikimediaAudioSource>((sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<AudioOptions>>().Value;
                client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
                client.MaxResponseContentBufferSize = WikimediaAudioSource.MaxResponseBytes;
                client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", settings.UserAgent);
            })
            // Không theo redirect để chỉ tải từ đúng các host đã kiểm tra.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });

        services.AddSingleton<IAudioStorage, LocalAudioStorage>();
        services.AddScoped<IPronunciationAudioLookup, PronunciationAudioLookup>();
        services.AddScoped<PronunciationAudioProcessor>();
        services.AddHostedService<PronunciationAudioWorker>();
        return services;
    }
}

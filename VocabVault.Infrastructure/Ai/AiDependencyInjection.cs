using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VocabVault.Application.Interfaces;
using VocabVault.Infrastructure.Ai.Gemini;

namespace VocabVault.Infrastructure.Ai;

public static class AiDependencyInjection
{
    /// <summary>
    /// Đăng ký nhà cung cấp AI. Đổi model: sửa "Ai:Gemini:Model" trong cấu hình.
    /// Đổi nhà cung cấp: viết class mới implement <see cref="IAiTextGenerator"/> và thay đăng ký ở đây;
    /// Application và API không cần thay đổi.
    /// </summary>
    public static IServiceCollection AddAiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GeminiOptions>()
            .Bind(configuration.GetSection(GeminiOptions.SectionName))
            .Validate(settings =>
                    !string.IsNullOrWhiteSpace(settings.Model) &&
                    Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out _) &&
                    settings.TimeoutSeconds > 0,
                "Ai:Gemini configuration is invalid.")
            .ValidateOnStart();

        services.AddHttpClient<IAiTextGenerator, GeminiTextGenerator>((sp, client) =>
        {
            var settings = sp.GetRequiredService<IOptions<GeminiOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
        });

        return services;
    }
}

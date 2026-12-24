using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using VocabVault.Infrastructure.Audio;

namespace VocabVault.Api.Extensions;

public static class AudioFilesExtension
{
    /// <summary>Phục vụ file audio phát âm công khai (thẻ audio của trình duyệt không gửi được access token).</summary>
    public static WebApplication UsePronunciationAudioFiles(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<AudioOptions>>().Value;
        var root = Path.GetFullPath(options.StoragePath, app.Environment.ContentRootPath);
        Directory.CreateDirectory(root);

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(root),
            RequestPath = AudioOptions.RequestPath,
            OnPrepareResponse = context =>
                context.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable"
        });
        return app;
    }
}

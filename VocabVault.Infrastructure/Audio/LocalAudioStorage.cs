using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace VocabVault.Infrastructure.Audio;

/// <summary>Nơi lưu file audio. Chuyển sang S3/R2: viết implementation khác và đổi đăng ký DI.</summary>
internal interface IAudioStorage
{
    Task SaveAsync(string key, byte[] content, CancellationToken cancellationToken);
}

internal sealed class LocalAudioStorage(IOptions<AudioOptions> options, IHostEnvironment environment) : IAudioStorage
{
    private readonly string _root = Path.GetFullPath(options.Value.StoragePath, environment.ContentRootPath);

    public async Task SaveAsync(string key, byte[] content, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_root, key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // Ghi file tạm rồi đổi tên để không bao giờ phục vụ file ghi dở.
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            await File.WriteAllBytesAsync(temporaryPath, content, cancellationToken);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}

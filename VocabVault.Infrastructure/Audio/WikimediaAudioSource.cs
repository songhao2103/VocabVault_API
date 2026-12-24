using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VocabVault.Infrastructure.Audio;

internal sealed record DownloadedAudio(byte[] Content, string SourceUrl, string? Author, string License, string? LicenseUrl);

/// <summary>
/// Lấy audio phát âm: dictionaryapi.dev cho biết từ ứng với file nào trên Wikimedia Commons,
/// sau đó tải bản MP3 và thông tin giấy phép trực tiếp từ Commons.
/// </summary>
internal sealed partial class WikimediaAudioSource(HttpClient http)
{
    public const long MaxResponseBytes = 1024 * 1024;

    private const string DictionaryUrl = "https://api.dictionaryapi.dev/api/v2/entries/en/";
    private const string CommonsHost = "commons.wikimedia.org";
    private const string UploadHost = "upload.wikimedia.org";

    /// <summary>Trả về null khi nguồn không có audio phù hợp; ném exception khi lỗi tạm thời.</summary>
    public async Task<DownloadedAudio?> DownloadAsync(string text, string accent, CancellationToken cancellationToken)
    {
        foreach (var pageId in await FindCommonsPageIdsAsync(text, accent, cancellationToken))
        {
            if (await DownloadPageAsync(pageId, cancellationToken) is { } audio)
                return audio;
        }

        return null;
    }

    private async Task<IReadOnlyList<string>> FindCommonsPageIdsAsync(string text, string accent, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(DictionaryUrl + Uri.EscapeDataString(text), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return [];
        response.EnsureSuccessStatusCode();

        using var json = await ReadJsonAsync(response, cancellationToken);

        // Chỉ nhận đúng "{từ}-us.mp3" / "{từ}-uk.mp3"; các biến thể như "record-1-us.mp3" không rõ cách đọc nào.
        var expectedFile = $"{text}-{accent}.mp3";
        return Items(json.RootElement)
            .SelectMany(entry => Items(Property(entry, "phonetics")))
            .Where(x => string.Equals(FileNameOf(Text(x, "audio")), expectedFile, StringComparison.OrdinalIgnoreCase))
            .Select(x => CommonsPageIdOf(Text(x, "sourceUrl")))
            .OfType<string>()
            .Distinct()
            .ToArray();
    }

    private async Task<DownloadedAudio?> DownloadPageAsync(string pageId, CancellationToken cancellationToken)
    {
        var url = $"https://{CommonsHost}/w/api.php?action=query&format=json&formatversion=2&prop=videoinfo" +
                  "&viprop=url%7Cmime%7Cderivatives%7Cextmetadata" +
                  $"&viextmetadatafilter=LicenseShortName%7CLicenseUrl%7CArtist&pageids={pageId}";
        using var response = await http.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var json = await ReadJsonAsync(response, cancellationToken);
        if (Property(json.RootElement, "error") is not null)
            throw new HttpRequestException($"Commons API trả lỗi: {json.RootElement.GetRawText()}");

        var info = Items(Property(Property(json.RootElement, "query"), "pages"))
            .SelectMany(page => Items(Property(page, "videoinfo")))
            .Select(x => (JsonElement?)x)
            .FirstOrDefault();

        var metadata = Property(info, "extmetadata");
        var license = PlainText(Text(Property(metadata, "LicenseShortName"), "value"));
        var sourceUrl = Text(info, "descriptionurl");
        var mp3Url = FindMp3Url(info);
        // Không rõ giấy phép thì không thể ghi nguồn đúng, nên không dùng.
        if (license is null || sourceUrl is null || mp3Url is null) return null;

        var content = await DownloadMp3Async(mp3Url, cancellationToken);
        return new DownloadedAudio(
            content,
            sourceUrl,
            PlainText(Text(Property(metadata, "Artist"), "value")),
            license,
            Text(Property(metadata, "LicenseUrl"), "value"));
    }

    private static Uri? FindMp3Url(JsonElement? info)
    {
        var url = Text(info, "mime") == "audio/mpeg"
            ? Text(info, "url")
            : Items(Property(info, "derivatives"))
                .Where(x => Text(x, "transcodekey") == "mp3")
                .Select(x => Text(x, "src"))
                .FirstOrDefault();

        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
               && uri.Scheme == Uri.UriSchemeHttps
               && uri.Host == UploadHost
            ? uri
            : null;
    }

    private async Task<byte[]> DownloadMp3Async(Uri url, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var mediaType = response.Content.Headers.ContentType?.MediaType;
        if (mediaType != "audio/mpeg")
            throw new InvalidDataException($"File audio có Content-Type không hợp lệ: {mediaType}.");

        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        return content.Length > 0 ? content : throw new InvalidDataException("File audio rỗng.");
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
    }

    private static string? FileNameOf(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri) ? Uri.UnescapeDataString(uri.Segments[^1]) : null;

    private static string? CommonsPageIdOf(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Host != CommonsHost) return null;
        var match = PageIdRegex().Match(uri.Query);
        return match.Success ? match.Groups[1].Value : null;
    }

    /// <summary>Metadata của Commons có thể chứa HTML.</summary>
    private static string? PlainText(string? html)
    {
        if (html is null) return null;
        var text = WebUtility.HtmlDecode(HtmlTagRegex().Replace(html, " "));
        text = WhitespaceRegex().Replace(text, " ").Trim();
        return text.Length == 0 ? null : text;
    }

    private static JsonElement? Property(JsonElement? element, string name)
        => element is { ValueKind: JsonValueKind.Object } x && x.TryGetProperty(name, out var value) ? value : null;

    private static string? Text(JsonElement? element, string name)
        => Property(element, name) is { ValueKind: JsonValueKind.String } x ? x.GetString() : null;

    private static IEnumerable<JsonElement> Items(JsonElement? element)
        => element is { ValueKind: JsonValueKind.Array } x ? x.EnumerateArray() : [];

    [GeneratedRegex(@"[?&]curid=(\d+)(?:&|$)")]
    private static partial Regex PageIdRegex();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}

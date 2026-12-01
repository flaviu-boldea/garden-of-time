using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.SemanticKernel;

namespace GardenOfTime.Web;

public record InstagramPost(string? Caption, string Permalink, DateTimeOffset Timestamp, [property: JsonPropertyName("media_type")] string? MediaType);

public class InstagramFeed(IHttpClientFactory http, IConfiguration config, TimeProvider clock, ILogger<InstagramFeed> log)
{
    static readonly TimeSpan Ttl = TimeSpan.FromMinutes(15);
    readonly SemaphoreSlim gate = new(1, 1);
    IReadOnlyList<InstagramPost> cache = [];
    DateTimeOffset fetchedAt = DateTimeOffset.MinValue;

    public async Task<IReadOnlyList<InstagramPost>> GetLatestAsync(int count = 5, CancellationToken ct = default)
    {
        var token = config["Instagram:AccessToken"];
        if (string.IsNullOrEmpty(token)) return [];

        await gate.WaitAsync(ct);
        try
        {
            if (clock.GetUtcNow() - fetchedAt > Ttl)
            {
                try
                {
                    var url = $"https://graph.instagram.com/me/media?fields=caption,permalink,timestamp,media_type&limit=10&access_token={Uri.EscapeDataString(token)}";
                    using var res = await http.CreateClient().GetAsync(url, ct);
                    res.EnsureSuccessStatusCode();
                    using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
                    cache = doc.RootElement.GetProperty("data").Deserialize<List<InstagramPost>>() ?? [];
                }
                catch (Exception e) when (e is HttpRequestException or JsonException or KeyNotFoundException)
                {
                    // Keep serving the previous posts; retry after the TTL.
                    log.LogWarning(e, "Instagram feed refresh failed");
                }
                fetchedAt = clock.GetUtcNow();
            }
            return cache.Take(count).ToList();
        }
        finally { gate.Release(); }
    }
}

public class InstagramPlugin(InstagramFeed feed)
{
    [KernelFunction, Description("Returns the garden's latest Instagram posts (captions, dates, links): news, events, what is happening now.")]
    public async Task<string> GetLatestPosts()
    {
        var posts = await feed.GetLatestAsync();
        if (posts.Count == 0) return "No recent Instagram posts available.";
        return string.Join("\n\n", posts.Select(p => $"{p.Timestamp:yyyy-MM-dd} - {p.Caption ?? "(no caption)"}\n{p.Permalink}"));
    }
}

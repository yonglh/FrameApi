using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace FrameApi.Tests.Integration;

internal static class TestHttp
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static StringContent JsonBody(object obj)
        => new(JsonSerializer.Serialize(obj, JsonOptions), Encoding.UTF8, "application/json");

    public static async Task<JsonDocument> GetJson(this HttpClient client, string url)
    {
        using var resp = await client.GetAsync(url);
        resp.EnsureSuccessStatusCode();
        var stream = await resp.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(stream);
    }

    public static async Task<JsonDocument> PostJson(this HttpClient client, string url, object body)
    {
        using var resp = await client.PostAsync(url, JsonBody(body));
        resp.EnsureSuccessStatusCode();
        var stream = await resp.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(stream);
    }
}

using System.Text.Json;

namespace RoyaClinic.Website.Services.Gateways
{
    /// <summary>Calls the companies. Addresses and bodies carry keys, so they are never logged.</summary>
    public class GatewayClient
    {
        private readonly HttpClient _http;

        public GatewayClient(HttpClient http) => _http = http;

        public Task<JsonElement> PostJson(string url, object body, params (string Name, string Value)[] headers) =>
            Send(url, JsonContent.Create(body), headers);

        public Task<JsonElement> PostForm(string url, Dictionary<string, string> body) =>
            Send(url, new FormUrlEncodedContent(body));

        private async Task<JsonElement> Send(string url, HttpContent content, params (string Name, string Value)[] headers)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
                request.Headers.Accept.ParseAdd("application/json");
                foreach (var (name, value) in headers)
                {
                    request.Headers.Add(name, value);
                }
                using var response = await _http.SendAsync(request);
                // These companies also explain a refusal in the body, with an error status.
                return await response.Content.ReadFromJsonAsync<JsonElement>();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or FormatException)
            {
                // The original message can contain the address, and with it the key.
                throw new GatewayException("شرکت ارائه‌دهنده پاسخ درستی نداد. بعداً دوباره تلاش کنید");
            }
        }
    }

    internal static class GatewayJson
    {
        /// <summary>A nested value as text, or null. Numbers and texts are treated alike.</summary>
        public static string? Text(this JsonElement json, params string[] path)
        {
            foreach (var name in path)
            {
                // An empty list stands for "nothing" in some answers.
                if (json.ValueKind != JsonValueKind.Object || !json.TryGetProperty(name, out json))
                {
                    return null;
                }
            }
            return json.ValueKind is JsonValueKind.String or JsonValueKind.Number ? json.ToString() : null;
        }
    }
}

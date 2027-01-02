using System.Net;
using System.Text;

namespace RoyaClinic.Website.RegressionTests;

public sealed class FakeCompanies : HttpMessageHandler
{
    public List<(string Url, string Body, string? ApiKey)> Requests { get; } = new();

    /// <summary>Return null to act as if the company cannot be reached.</summary>
    public Func<string, string?> Answer { get; set; } = _ => null;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.ToString();
        Requests.Add((url, await request.Content!.ReadAsStringAsync(cancellationToken),
            request.Headers.TryGetValues("X-API-KEY", out var keys) ? keys.Single() : null));
        var answer = Answer(url) ?? throw new HttpRequestException("No connection to " + url);
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(answer, Encoding.UTF8, "application/json") };
    }

    // One instance serves the whole test.
    protected override void Dispose(bool disposing)
    {
    }
}

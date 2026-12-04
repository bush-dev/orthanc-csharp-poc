using System.Net;

namespace OrthancCsharpPoc.UnitTests.Helpers;

/// <summary>Mock <see cref="HttpMessageHandler"/> that records requests and returns scripted responses.</summary>
public sealed class RecordingHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

    public RecordingHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    {
        _responder = responder ?? throw new ArgumentNullException(nameof(responder));
    }

    public RecordingHttpMessageHandler(HttpStatusCode statusCode, string jsonBody)
        : this((_, _) => Task.FromResult(JsonResponse(statusCode, jsonBody)))
    {
    }

    public List<HttpRequestMessage> Requests { get; } = [];

    public List<string?> RequestBodies { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        string? body = null;
        if (request.Content is not null)
        {
            body = await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }

        Requests.Add(request);
        RequestBodies.Add(body);
        return await _responder(request, cancellationToken).ConfigureAwait(false);
    }

    public static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json)
        => new(statusCode)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
}

using System.Net.Http.Json;
using System.Text.Json;
using OrthancCsharpPoc.Orthanc.Anonymization;
using OrthancCsharpPoc.Orthanc.Models;

namespace OrthancCsharpPoc.Orthanc;

/// <summary>
/// Typed HttpClient implementation of <see cref="IOrthancClient"/>.
/// Lifetime is managed by <c>IHttpClientFactory</c> — do not dispose the injected HttpClient.
/// </summary>
public sealed class OrthancClient : IOrthancClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http;

    public OrthancClient(HttpClient http)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
    }

    public async Task<OrthancSystemInfo> GetSystemAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _http.GetAsync("system", cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, "GET system", cancellationToken).ConfigureAwait(false);

        var info = await response.Content
            .ReadFromJsonAsync<OrthancSystemInfo>(JsonOptions, cancellationToken)
            .ConfigureAwait(false);

        return info ?? throw new InvalidOperationException("Orthanc /system returned an empty body.");
    }

    public Task<IReadOnlyList<string>> ListPatientsAsync(CancellationToken cancellationToken = default)
        => GetIdListAsync("patients", cancellationToken);

    public Task<IReadOnlyList<string>> ListStudiesAsync(CancellationToken cancellationToken = default)
        => GetIdListAsync("studies", cancellationToken);

    public Task<IReadOnlyList<string>> ListSeriesAsync(CancellationToken cancellationToken = default)
        => GetIdListAsync("series", cancellationToken);

    public Task<IReadOnlyList<string>> ListInstancesAsync(CancellationToken cancellationToken = default)
        => GetIdListAsync("instances", cancellationToken);

    public async Task<JsonElement> GetStudyAsync(string studyId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(studyId);
        return await GetJsonAsync($"studies/{Uri.EscapeDataString(studyId)}", cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<JsonElement> GetStudyMetadataAsync(string studyId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(studyId);
        return await GetJsonAsync($"studies/{Uri.EscapeDataString(studyId)}/metadata", cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<JsonElement> AnonymizeStudyAsync(
        string studyId,
        AnonymizeRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(studyId);

        var payload = request ?? AnonymizationProfiles.DefaultResearch;
        using var response = await _http
            .PostAsJsonAsync(
                $"studies/{Uri.EscapeDataString(studyId)}/anonymize",
                payload,
                JsonOptions,
                cancellationToken)
            .ConfigureAwait(false);

        await EnsureSuccessAsync(response, $"POST studies/{studyId}/anonymize", cancellationToken)
            .ConfigureAwait(false);

        return await ReadJsonElementAsync(response, cancellationToken).ConfigureAwait(false);
    }

    public async Task<JsonElement> UploadInstanceAsync(
        Stream dicomStream,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dicomStream);
        if (!dicomStream.CanRead)
        {
            throw new ArgumentException("DICOM stream must be readable.", nameof(dicomStream));
        }

        using var content = new StreamContent(dicomStream);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/dicom");

        using var response = await _http
            .PostAsync("instances", content, cancellationToken)
            .ConfigureAwait(false);

        await EnsureSuccessAsync(response, "POST instances", cancellationToken).ConfigureAwait(false);
        return await ReadJsonElementAsync(response, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<string>> GetIdListAsync(string relativePath, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync(relativePath, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, $"GET {relativePath}", cancellationToken).ConfigureAwait(false);

        var ids = await response.Content
            .ReadFromJsonAsync<List<string>>(JsonOptions, cancellationToken)
            .ConfigureAwait(false);

        return ids ?? [];
    }

    private async Task<JsonElement> GetJsonAsync(string relativePath, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync(relativePath, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, $"GET {relativePath}", cancellationToken).ConfigureAwait(false);
        return await ReadJsonElementAsync(response, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<JsonElement> ReadJsonElementAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        return document.RootElement.Clone();
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        string operation,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var snippet = body.Length <= 400 ? body : body[..400] + "…";
        throw new HttpRequestException(
            $"Orthanc {operation} failed ({(int)response.StatusCode} {response.ReasonPhrase}): {snippet}");
    }
}

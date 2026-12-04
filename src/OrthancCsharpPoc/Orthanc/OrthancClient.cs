using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using OrthancCsharpPoc.Configuration;

namespace OrthancCsharpPoc.Orthanc;

/// <summary>
/// Thin HttpClient wrapper over the Orthanc REST API.
/// Focus of this PoC: research / biobank path via Orthanc JSON, not native DICOM C-STORE.
/// </summary>
public sealed class OrthancClient : IDisposable
{
    private static readonly JsonSerializerOptions PrettyJson = new()
    {
        WriteIndented = true
    };

    private readonly HttpClient _http;
    private readonly bool _ownsHttp;

    public OrthancClient(OrthancOptions options, HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        var baseUrl = options.BaseUrl.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new ArgumentException("Orthanc BaseUrl must not be empty.", nameof(options));
        }

        if (httpClient is null)
        {
            _http = new HttpClient
            {
                BaseAddress = new Uri(baseUrl + "/"),
                Timeout = TimeSpan.FromSeconds(60)
            };
            _ownsHttp = true;
        }
        else
        {
            _http = httpClient;
            _http.BaseAddress ??= new Uri(baseUrl + "/");
            _ownsHttp = false;
        }

        if (!string.IsNullOrWhiteSpace(options.Username))
        {
            var raw = $"{options.Username}:{options.Password}";
            var token = Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", token);
        }

        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<string> GetSystemAsync(CancellationToken cancellationToken = default)
    {
        return await GetRawAsync("system", cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> ListPatientsAsync(CancellationToken cancellationToken = default)
    {
        return await GetIdListAsync("patients", cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> ListStudiesAsync(CancellationToken cancellationToken = default)
    {
        return await GetIdListAsync("studies", cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> ListSeriesAsync(CancellationToken cancellationToken = default)
    {
        return await GetIdListAsync("series", cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> ListInstancesAsync(CancellationToken cancellationToken = default)
    {
        return await GetIdListAsync("instances", cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> GetStudyMetadataAsync(string studyId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(studyId);
        // Orthanc returns a JSON array of instance-level metadata for the study.
        return await GetRawAsync($"studies/{Uri.EscapeDataString(studyId)}/metadata", cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<string> GetStudyAsync(string studyId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(studyId);
        return await GetRawAsync($"studies/{Uri.EscapeDataString(studyId)}", cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Calls Orthanc POST /studies/{id}/anonymize with a research-oriented Keep/Replace payload.
    /// Returns the anonymized resource JSON (new Orthanc IDs). No PHI is logged by this method.
    /// </summary>
    public async Task<string> AnonymizeStudyAsync(
        string studyId,
        object? anonymizePayload = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(studyId);

        var payload = anonymizePayload ?? AnonymizationProfiles.DefaultResearchPayload;
        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await _http
            .PostAsync($"studies/{Uri.EscapeDataString(studyId)}/anonymize", content, cancellationToken)
            .ConfigureAwait(false);

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Orthanc anonymize failed ({(int)response.StatusCode} {response.ReasonPhrase}): {Truncate(body)}");
        }

        return PrettyPrintIfJson(body);
    }

    public void Dispose()
    {
        if (_ownsHttp)
        {
            _http.Dispose();
        }
    }

    private async Task<IReadOnlyList<string>> GetIdListAsync(string relativePath, CancellationToken cancellationToken)
    {
        var raw = await GetRawAsync(relativePath, cancellationToken).ConfigureAwait(false);
        var ids = JsonSerializer.Deserialize<List<string>>(raw) ?? [];
        return ids;
    }

    private async Task<string> GetRawAsync(string relativePath, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync(relativePath, cancellationToken).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Orthanc GET {relativePath} failed ({(int)response.StatusCode} {response.ReasonPhrase}): {Truncate(body)}");
        }

        return PrettyPrintIfJson(body);
    }

    private static string PrettyPrintIfJson(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return JsonSerializer.Serialize(doc.RootElement, PrettyJson);
        }
        catch (JsonException)
        {
            return body;
        }
    }

    private static string Truncate(string value, int max = 400)
        => value.Length <= max ? value : value[..max] + "…";
}

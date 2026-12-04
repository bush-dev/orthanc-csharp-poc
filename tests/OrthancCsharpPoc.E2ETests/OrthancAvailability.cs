namespace OrthancCsharpPoc.E2ETests;

internal static class OrthancAvailability
{
    public const string DefaultBaseUrl = "http://localhost:8042";

    private static readonly Lazy<bool> Available = new(Probe, LazyThreadSafetyMode.ExecutionAndPublication);

    public static bool IsAvailable => Available.Value;

    public static string? SkipReason =>
        IsAvailable ? null : $"Orthanc is not reachable at {DefaultBaseUrl} (start with: docker compose up -d).";

    private static bool Probe()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            using var response = http.GetAsync($"{DefaultBaseUrl}/system").GetAwaiter().GetResult();
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}

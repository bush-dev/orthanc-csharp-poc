namespace OrthancCsharpPoc.Configuration;

/// <summary>
/// Connection settings for an Orthanc REST endpoint (default HTTP port 8042).
/// Bound via the options pattern from the "Orthanc" configuration section.
/// </summary>
public sealed class OrthancOptions
{
    public const string SectionName = "Orthanc";

    /// <summary>Base URL without trailing slash. Default: http://localhost:8042</summary>
    public string BaseUrl { get; set; } = "http://localhost:8042";

    /// <summary>Optional Orthanc HTTP basic-auth user (leave empty when auth is disabled).</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>Optional Orthanc HTTP basic-auth password (do not commit real secrets).</summary>
    public string Password { get; set; } = string.Empty;
}

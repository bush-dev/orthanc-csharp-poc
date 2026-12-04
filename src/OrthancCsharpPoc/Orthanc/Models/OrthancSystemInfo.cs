using System.Text.Json.Serialization;

namespace OrthancCsharpPoc.Orthanc.Models;

/// <summary>Subset of Orthanc GET /system used by this PoC.</summary>
public sealed class OrthancSystemInfo
{
    [JsonPropertyName("Name")]
    public string? Name { get; init; }

    [JsonPropertyName("Version")]
    public string? Version { get; init; }

    [JsonPropertyName("ApiVersion")]
    public int? ApiVersion { get; init; }

    [JsonPropertyName("DatabaseVersion")]
    public int? DatabaseVersion { get; init; }

    [JsonPropertyName("DicomAet")]
    public string? DicomAet { get; init; }

    [JsonPropertyName("DicomPort")]
    public int? DicomPort { get; init; }

    [JsonPropertyName("HttpPort")]
    public int? HttpPort { get; init; }
}

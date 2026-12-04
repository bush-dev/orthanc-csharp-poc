using System.Text.Json.Serialization;

namespace OrthancCsharpPoc.Orthanc.Anonymization;

/// <summary>
/// Body for Orthanc POST /studies/{id}/anonymize.
/// See https://orthanc.uclouvain.be/api/#tag/Studies/paths/~1studies~1{id}~1anonymize/post
/// </summary>
public sealed class AnonymizeRequest
{
    [JsonPropertyName("Keep")]
    public IReadOnlyList<string>? Keep { get; init; }

    [JsonPropertyName("Replace")]
    public IReadOnlyDictionary<string, string>? Replace { get; init; }

    [JsonPropertyName("KeepPrivateTags")]
    public bool KeepPrivateTags { get; init; }

    [JsonPropertyName("Force")]
    public bool Force { get; init; } = true;
}

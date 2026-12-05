using System.Text.Json;
using OrthancCsharpPoc.Orthanc.Anonymization;
using OrthancCsharpPoc.Orthanc.Models;

namespace OrthancCsharpPoc.Orthanc;

/// <summary>Orthanc REST surface used by this PoC (research / store path via HTTP JSON).</summary>
public interface IOrthancClient
{
    Task<OrthancSystemInfo> GetSystemAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListPatientsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListStudiesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListSeriesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListInstancesAsync(CancellationToken cancellationToken = default);

    Task<JsonElement> GetStudyAsync(string studyId, CancellationToken cancellationToken = default);

    Task<JsonElement> GetStudyMetadataAsync(string studyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// POST /studies/{id}/anonymize. Returns Orthanc JSON for the new anonymized resource.
    /// </summary>
    Task<JsonElement> AnonymizeStudyAsync(
        string studyId,
        AnonymizeRequest? request = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// POST /instances — upload a raw DICOM file (application/dicom).
    /// Returns Orthanc JSON (<c>ID</c>, <c>ParentStudy</c>, …).
    /// </summary>
    Task<JsonElement> UploadInstanceAsync(
        Stream dicomStream,
        CancellationToken cancellationToken = default);
}

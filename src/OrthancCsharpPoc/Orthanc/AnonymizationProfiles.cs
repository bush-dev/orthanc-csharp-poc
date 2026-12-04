namespace OrthancCsharpPoc.Orthanc;

/// <summary>
/// Documents Orthanc anonymization for a research / EHDS-oriented store (no PHI).
///
/// Orthanc endpoint: POST /studies/{id}/anonymize
/// Docs: https://orthanc.uclouvain.be/api/#tag/Studies/paths/~1studies~1{id}~1anonymize/post
///
/// Typical DICOM tags cleared or replaced by Orthanc's default anonymization (non-exhaustive):
/// - PatientName (0010,0010)
/// - PatientID (0010,0020)
/// - PatientBirthDate (0010,0030)
/// - PatientSex (0010,0040) — may be kept depending on profile
/// - OtherPatientIDs / PatientAddress / PatientTelephoneNumbers
/// - StudyID, AccessionNumber, ReferringPhysicianName
/// - InstitutionName / OperatorsName (often replaced or removed)
///
/// This PoC sends an explicit Keep/Replace body so the research intent is visible in code.
/// If your Orthanc build rejects the payload shape, fall back to "{}" (Orthanc defaults).
/// </summary>
public static class AnonymizationProfiles
{
    /// <summary>
    /// Research-store payload: keep modality/study dates useful for analysis,
    /// replace patient identifiers with synthetic values.
    /// </summary>
    public static object DefaultResearchPayload { get; } = new
    {
        Keep = new[]
        {
            "StudyDescription",
            "SeriesDescription",
            "Modality",
            "BodyPartExamined",
            "ProtocolName"
        },
        Replace = new Dictionary<string, string>
        {
            ["PatientName"] = "RESEARCH^ANON",
            ["PatientID"] = "ANON-RESEARCH-0001",
            ["PatientBirthDate"] = "19700101",
            ["AccessionNumber"] = "ANON-ACC-0001"
        },
        KeepPrivateTags = false,
        Force = true
    };

    /// <summary>
    /// Minimal stub documenting the API when you only want Orthanc's built-in rules.
    /// </summary>
    public static object EmptyPayload { get; } = new { };
}

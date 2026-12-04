namespace OrthancCsharpPoc.Orthanc.Anonymization;

/// <summary>
/// Research-oriented anonymization profiles for Orthanc (no PHI in this PoC).
/// Typical tags cleared/replaced by Orthanc defaults include PatientName, PatientID,
/// PatientBirthDate, AccessionNumber, ReferringPhysicianName, and related identifiers.
/// </summary>
public static class AnonymizationProfiles
{
    /// <summary>
    /// Keep modality/description tags useful for analysis; replace patient identifiers
    /// with synthetic values.
    /// </summary>
    public static AnonymizeRequest DefaultResearch { get; } = new()
    {
        Keep =
        [
            "StudyDescription",
            "SeriesDescription",
            "Modality",
            "BodyPartExamined",
            "ProtocolName"
        ],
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

    /// <summary>Empty body — Orthanc applies its built-in anonymization rules.</summary>
    public static AnonymizeRequest Empty { get; } = new();
}

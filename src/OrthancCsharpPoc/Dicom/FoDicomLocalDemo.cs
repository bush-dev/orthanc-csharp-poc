using FellowOakDicom;

namespace OrthancCsharpPoc.Dicom;

/// <summary>
/// Minimal fo-dicom usage: build a synthetic Secondary Capture (no PHI).
/// This is a library demo for the research PoC — not an INFINITT / hospital PACS client.
/// Native DICOM networking (C-FIND / C-STORE to clinical systems) is out of scope; see
/// <c>stubs/FoDicomHospitalPath.Stub.cs</c> for the hospital-path note only.
/// </summary>
public static class FoDicomLocalDemo
{
    public const string ScopeNote =
        "fo-dicom tutaj tylko do lokalnego, syntetycznego DICOM; integracja INFINITT / PACS nie jest częścią tego PoC.";

    /// <summary>Creates an in-memory DICOM file with synthetic identifiers.</summary>
    public static DicomFile CreateSyntheticSecondaryCapture()
    {
        var dataset = new DicomDataset
        {
            { DicomTag.SOPClassUID, DicomUID.SecondaryCaptureImageStorage },
            { DicomTag.SOPInstanceUID, DicomUID.Generate() },
            { DicomTag.StudyInstanceUID, DicomUID.Generate() },
            { DicomTag.SeriesInstanceUID, DicomUID.Generate() },
            { DicomTag.PatientName, "SYNTHETIC^SAMPLE" },
            { DicomTag.PatientID, "POC-ANON-001" },
            { DicomTag.PatientBirthDate, "19700101" },
            { DicomTag.PatientSex, "O" },
            { DicomTag.StudyDate, "20240101" },
            { DicomTag.StudyTime, "120000" },
            { DicomTag.StudyID, "STUDY1" },
            { DicomTag.AccessionNumber, "ACC-POC-1" },
            { DicomTag.Modality, "OT" },
            { DicomTag.SeriesNumber, "1" },
            { DicomTag.InstanceNumber, "1" },
            { DicomTag.Manufacturer, "OrthancCsharpPoc" },
            { DicomTag.SamplesPerPixel, (ushort)1 },
            { DicomTag.PhotometricInterpretation, "MONOCHROME2" },
            { DicomTag.Rows, (ushort)16 },
            { DicomTag.Columns, (ushort)16 },
            { DicomTag.BitsAllocated, (ushort)8 },
            { DicomTag.BitsStored, (ushort)8 },
            { DicomTag.HighBit, (ushort)7 },
            { DicomTag.PixelRepresentation, (ushort)0 },
            { DicomTag.PixelData, Enumerable.Range(0, 256).Select(i => (byte)((i * 7) % 256)).ToArray() }
        };

        return new DicomFile(dataset);
    }

    public static async Task WriteSyntheticSecondaryCaptureAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var file = CreateSyntheticSecondaryCapture();
        await file.SaveAsync(path).WaitAsync(cancellationToken).ConfigureAwait(false);
    }
}

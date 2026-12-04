using FellowOakDicom;

namespace OrthancCsharpPoc.E2ETests;

internal static class SyntheticDicom
{
    /// <summary>Builds a tiny Secondary Capture instance with synthetic (non-PHI) identifiers.</summary>
    public static byte[] CreateSecondaryCaptureBytes()
    {
        var dataset = new DicomDataset
        {
            { DicomTag.SOPClassUID, DicomUID.SecondaryCaptureImageStorage },
            { DicomTag.SOPInstanceUID, DicomUID.Generate() },
            { DicomTag.StudyInstanceUID, DicomUID.Generate() },
            { DicomTag.SeriesInstanceUID, DicomUID.Generate() },
            { DicomTag.PatientName, "SYNTHETIC^E2E" },
            { DicomTag.PatientID, "E2E-ANON-001" },
            { DicomTag.PatientBirthDate, "19700101" },
            { DicomTag.PatientSex, "O" },
            { DicomTag.StudyDate, "20240101" },
            { DicomTag.StudyTime, "120000" },
            { DicomTag.StudyID, "E2ESTUDY" },
            { DicomTag.AccessionNumber, "E2E-ACC-1" },
            { DicomTag.Modality, "OT" },
            { DicomTag.SeriesNumber, "1" },
            { DicomTag.InstanceNumber, "1" },
            { DicomTag.Manufacturer, "OrthancCsharpPoc.E2E" },
            { DicomTag.SamplesPerPixel, (ushort)1 },
            { DicomTag.PhotometricInterpretation, "MONOCHROME2" },
            { DicomTag.Rows, (ushort)8 },
            { DicomTag.Columns, (ushort)8 },
            { DicomTag.BitsAllocated, (ushort)8 },
            { DicomTag.BitsStored, (ushort)8 },
            { DicomTag.HighBit, (ushort)7 },
            { DicomTag.PixelRepresentation, (ushort)0 },
            { DicomTag.PixelData, Enumerable.Range(0, 64).Select(i => (byte)(i * 3)).ToArray() }
        };

        var file = new DicomFile(dataset);
        using var stream = new MemoryStream();
        file.Save(stream);
        return stream.ToArray();
    }
}

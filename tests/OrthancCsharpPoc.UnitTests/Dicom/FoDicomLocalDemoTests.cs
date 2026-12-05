using OrthancCsharpPoc.Dicom;

namespace OrthancCsharpPoc.UnitTests.Dicom;

public sealed class FoDicomLocalDemoTests
{
    [Fact]
    public void CreateSyntheticSecondaryCapture_ProducesReadableDicomFile()
    {
        var file = FoDicomLocalDemo.CreateSyntheticSecondaryCapture();

        Assert.NotNull(file.Dataset);
        Assert.False(string.IsNullOrWhiteSpace(file.Dataset.GetSingleValue<string>(FellowOakDicom.DicomTag.PatientID)));
        Assert.Equal("OT", file.Dataset.GetSingleValue<string>(FellowOakDicom.DicomTag.Modality));
        Assert.Contains("syntetycznego", FoDicomLocalDemo.ScopeNote, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WriteSyntheticSecondaryCaptureAsync_WritesNonEmptyFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"orthanc-poc-{Guid.NewGuid():N}.dcm");
        try
        {
            await FoDicomLocalDemo.WriteSyntheticSecondaryCaptureAsync(path);

            Assert.True(File.Exists(path));
            Assert.True(new FileInfo(path).Length > 128);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}

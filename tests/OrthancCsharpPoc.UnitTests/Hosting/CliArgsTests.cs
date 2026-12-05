using OrthancCsharpPoc.Hosting;

namespace OrthancCsharpPoc.UnitTests.Hosting;

public sealed class CliArgsTests
{
    [Fact]
    public void Parse_UploadAndWriteSampleDicom()
    {
        var cli = CliArgs.Parse(
        [
            "--upload", "/tmp/a.dcm",
            "--write-sample-dicom", "/tmp/b.dcm",
            "--anonymize",
            "--study-id", "study-1",
            "--base-url", "http://orthanc:8042"
        ]);

        Assert.Equal("/tmp/a.dcm", cli.UploadPath);
        Assert.Equal("/tmp/b.dcm", cli.WriteSampleDicomPath);
        Assert.True(cli.Anonymize);
        Assert.Equal("study-1", cli.StudyId);
        Assert.Equal("http://orthanc:8042", cli.BaseUrl);
        Assert.False(cli.Help);
    }
}

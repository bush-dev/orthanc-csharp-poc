using System.Net;
using System.Text.Json;
using OrthancCsharpPoc.Orthanc;
using OrthancCsharpPoc.Orthanc.Anonymization;
using OrthancCsharpPoc.UnitTests.Helpers;

namespace OrthancCsharpPoc.UnitTests.Orthanc;

public sealed class OrthancClientTests
{
    [Fact]
    public async Task GetSystemAsync_DeserializesOrthancPayload()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.OK,
            """{"Name":"OrthancCsharpPoc","Version":"1.13.1","ApiVersion":32,"DatabaseVersion":6,"DicomAet":"ORTHANC","DicomPort":4242,"HttpPort":8042}""");
        using var http = CreateClient(handler);
        var sut = new OrthancClient(http);

        var info = await sut.GetSystemAsync();

        Assert.Equal("OrthancCsharpPoc", info.Name);
        Assert.Equal("1.13.1", info.Version);
        Assert.Equal(32, info.ApiVersion);
        Assert.Equal(8042, info.HttpPort);
        Assert.Equal("ORTHANC", info.DicomAet);
        Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, handler.Requests[0].Method);
        Assert.Equal("/system", handler.Requests[0].RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task ListPatientsAsync_ReturnsIds()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.OK,
            """["patient-a","patient-b"]""");
        using var http = CreateClient(handler);
        var sut = new OrthancClient(http);

        var ids = await sut.ListPatientsAsync();

        Assert.Equal(["patient-a", "patient-b"], ids);
        Assert.Equal("/patients", handler.Requests[0].RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task ListStudiesSeriesInstances_HitExpectedPaths()
    {
        var handler = new RecordingHttpMessageHandler(
            (_, _) => Task.FromResult(
                RecordingHttpMessageHandler.JsonResponse(HttpStatusCode.OK, """["id-1"]""")));
        using var http = CreateClient(handler);
        var sut = new OrthancClient(http);

        Assert.Equal(["id-1"], await sut.ListStudiesAsync());
        Assert.Equal(["id-1"], await sut.ListSeriesAsync());
        Assert.Equal(["id-1"], await sut.ListInstancesAsync());

        Assert.Equal(
            ["/studies", "/series", "/instances"],
            handler.Requests.Select(r => r.RequestUri!.AbsolutePath).ToArray());
    }

    [Fact]
    public async Task GetStudyAsync_ReturnsJsonAndEscapesStudyId()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.OK,
            """{"ID":"study/with spaces","Type":"Study"}""");
        using var http = CreateClient(handler);
        var sut = new OrthancClient(http);

        var json = await sut.GetStudyAsync("study/with spaces");

        Assert.Equal("Study", json.GetProperty("Type").GetString());
        Assert.Equal("/studies/study%2Fwith%20spaces", handler.Requests[0].RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task AnonymizeStudyAsync_PostsDefaultResearchProfileWhenRequestNull()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.OK,
            """{"ID":"anon-study","Type":"Study","IsAnonymization":true}""");
        using var http = CreateClient(handler);
        var sut = new OrthancClient(http);

        var result = await sut.AnonymizeStudyAsync("study-1");

        Assert.Equal("anon-study", result.GetProperty("ID").GetString());
        Assert.True(result.GetProperty("IsAnonymization").GetBoolean());
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.Equal("/studies/study-1/anonymize", handler.Requests[0].RequestUri!.AbsolutePath);

        using var body = JsonDocument.Parse(handler.RequestBodies[0]!);
        Assert.Equal("RESEARCH^ANON", body.RootElement.GetProperty("Replace").GetProperty("PatientName").GetString());
        Assert.Contains(
            body.RootElement.GetProperty("Keep").EnumerateArray().Select(e => e.GetString()),
            x => x == "Modality");
    }

    [Fact]
    public async Task AnonymizeStudyAsync_UsesExplicitRequestBody()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.OK,
            """{"ID":"anon-2"}""");
        using var http = CreateClient(handler);
        var sut = new OrthancClient(http);
        var request = new AnonymizeRequest
        {
            Replace = new Dictionary<string, string> { ["PatientID"] = "CUSTOM-1" },
            Force = true
        };

        await sut.AnonymizeStudyAsync("study-2", request);

        using var body = JsonDocument.Parse(handler.RequestBodies[0]!);
        Assert.Equal("CUSTOM-1", body.RootElement.GetProperty("Replace").GetProperty("PatientID").GetString());
    }

    [Fact]
    public async Task GetSystemAsync_ThrowsHttpRequestExceptionOnErrorStatus()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.InternalServerError,
            """{"HttpError":"Internal Server Error","Message":"boom"}""");
        using var http = CreateClient(handler);
        var sut = new OrthancClient(http);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => sut.GetSystemAsync());

        Assert.Contains("GET system", ex.Message);
        Assert.Contains("500", ex.Message);
        Assert.Contains("boom", ex.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetStudyAsync_RejectsMissingStudyId(string? studyId)
    {
        using var http = CreateClient(new RecordingHttpMessageHandler(HttpStatusCode.OK, "{}"));
        var sut = new OrthancClient(http);

        await Assert.ThrowsAnyAsync<ArgumentException>(() => sut.GetStudyAsync(studyId!));
    }

    [Fact]
    public void Constructor_RejectsNullHttpClient()
    {
        Assert.Throws<ArgumentNullException>(() => new OrthancClient(null!));
    }

    [Fact]
    public async Task UploadInstanceAsync_PostsDicomBytesToInstances()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.OK,
            """{"ID":"inst-1","ParentStudy":"study-1","Status":"Success"}""");
        using var http = CreateClient(handler);
        var sut = new OrthancClient(http);
        var payload = "DICM-SYNTHETIC"u8.ToArray();

        await using var stream = new MemoryStream(payload);
        var result = await sut.UploadInstanceAsync(stream);

        Assert.Equal("inst-1", result.GetProperty("ID").GetString());
        Assert.Equal("study-1", result.GetProperty("ParentStudy").GetString());
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.Equal("/instances", handler.Requests[0].RequestUri!.AbsolutePath);
        Assert.Equal("application/dicom", handler.Requests[0].Content!.Headers.ContentType!.MediaType);
        Assert.Equal("DICM-SYNTHETIC", handler.RequestBodies[0]);
    }

    [Fact]
    public async Task UploadInstanceAsync_RejectsNullStream()
    {
        using var http = CreateClient(new RecordingHttpMessageHandler(HttpStatusCode.OK, "{}"));
        var sut = new OrthancClient(http);

        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.UploadInstanceAsync(null!));
    }

    private static HttpClient CreateClient(HttpMessageHandler handler)
        => new(handler) { BaseAddress = new Uri("http://localhost:8042/") };
}

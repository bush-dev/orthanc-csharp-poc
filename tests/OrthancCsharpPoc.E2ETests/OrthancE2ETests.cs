using System.Net.Http.Json;
using System.Text.Json;
using OrthancCsharpPoc.Orthanc;

namespace OrthancCsharpPoc.E2ETests;

public sealed class OrthancE2ETests
{
    [OrthancFact]
    public async Task Upload_List_Anonymize_AgainstLocalOrthanc()
    {
        using var http = new HttpClient
        {
            BaseAddress = new Uri(OrthancAvailability.DefaultBaseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(60)
        };
        var client = new OrthancClient(http);

        var system = await client.GetSystemAsync();
        Assert.False(string.IsNullOrWhiteSpace(system.Name));
        Assert.Equal(8042, system.HttpPort ?? 8042);

        var dicomBytes = SyntheticDicom.CreateSecondaryCaptureBytes();
        using var content = new ByteArrayContent(dicomBytes);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/dicom");

        using var uploadResponse = await http.PostAsync("instances", content);
        uploadResponse.EnsureSuccessStatusCode();

        await using var uploadStream = await uploadResponse.Content.ReadAsStreamAsync();
        using var uploadJson = await JsonDocument.ParseAsync(uploadStream);
        var parentStudy = uploadJson.RootElement.GetProperty("ParentStudy").GetString();
        Assert.False(string.IsNullOrWhiteSpace(parentStudy));

        var patients = await client.ListPatientsAsync();
        var studies = await client.ListStudiesAsync();
        var series = await client.ListSeriesAsync();
        var instances = await client.ListInstancesAsync();

        Assert.NotEmpty(patients);
        Assert.Contains(parentStudy!, studies);
        Assert.NotEmpty(series);
        Assert.NotEmpty(instances);

        var study = await client.GetStudyAsync(parentStudy!);
        Assert.Equal("Study", study.GetProperty("Type").GetString());
        Assert.Equal(parentStudy, study.GetProperty("ID").GetString());

        var metadata = await client.GetStudyMetadataAsync(parentStudy!);
        Assert.Equal(JsonValueKind.Array, metadata.ValueKind);

        var anonymized = await client.AnonymizeStudyAsync(parentStudy!);
        Assert.True(anonymized.GetProperty("IsAnonymization").GetBoolean());
        Assert.Equal(0, anonymized.GetProperty("FailedInstancesCount").GetInt32());

        var anonStudyId = anonymized.GetProperty("ID").GetString();
        Assert.False(string.IsNullOrWhiteSpace(anonStudyId));
        Assert.NotEqual(parentStudy, anonStudyId);

        var studiesAfter = await client.ListStudiesAsync();
        Assert.Contains(anonStudyId!, studiesAfter);
    }

    [OrthancFact]
    public async Task SystemEndpoint_ReturnsJsonViaRawHttp()
    {
        using var http = new HttpClient { BaseAddress = new Uri(OrthancAvailability.DefaultBaseUrl + "/") };
        var payload = await http.GetFromJsonAsync<JsonElement>("system");
        Assert.True(payload.TryGetProperty("HttpPort", out var port));
        Assert.Equal(8042, port.GetInt32());
    }
}

using System.Text.Json;
using OrthancCsharpPoc.Orthanc.Anonymization;

namespace OrthancCsharpPoc.UnitTests.Orthanc;

public sealed class AnonymizationProfilesTests
{
    [Fact]
    public void DefaultResearch_KeepsUsefulClinicalTags()
    {
        var profile = AnonymizationProfiles.DefaultResearch;

        Assert.NotNull(profile.Keep);
        Assert.Contains("Modality", profile.Keep);
        Assert.Contains("StudyDescription", profile.Keep);
        Assert.Contains("SeriesDescription", profile.Keep);
        Assert.Contains("BodyPartExamined", profile.Keep);
        Assert.Contains("ProtocolName", profile.Keep);
    }

    [Fact]
    public void DefaultResearch_ReplacesPatientIdentifiersWithSyntheticValues()
    {
        var profile = AnonymizationProfiles.DefaultResearch;

        Assert.NotNull(profile.Replace);
        Assert.Equal("RESEARCH^ANON", profile.Replace["PatientName"]);
        Assert.Equal("ANON-RESEARCH-0001", profile.Replace["PatientID"]);
        Assert.Equal("19700101", profile.Replace["PatientBirthDate"]);
        Assert.Equal("ANON-ACC-0001", profile.Replace["AccessionNumber"]);
        Assert.True(profile.Force);
        Assert.False(profile.KeepPrivateTags);
    }

    [Fact]
    public void Empty_HasNoKeepOrReplace()
    {
        var profile = AnonymizationProfiles.Empty;

        Assert.Null(profile.Keep);
        Assert.Null(profile.Replace);
    }

    [Fact]
    public void DefaultResearch_SerializesToOrthancJsonShape()
    {
        var json = JsonSerializer.Serialize(AnonymizationProfiles.DefaultResearch);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("Keep", out var keep));
        Assert.Equal(JsonValueKind.Array, keep.ValueKind);
        Assert.True(root.TryGetProperty("Replace", out var replace));
        Assert.Equal("RESEARCH^ANON", replace.GetProperty("PatientName").GetString());
        Assert.True(root.GetProperty("Force").GetBoolean());
        Assert.False(root.GetProperty("KeepPrivateTags").GetBoolean());
    }
}

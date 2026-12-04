namespace OrthancCsharpPoc.E2ETests;

/// <summary>xUnit fact that skips when local Orthanc is not listening on :8042.</summary>
public sealed class OrthancFactAttribute : FactAttribute
{
    public OrthancFactAttribute()
    {
        if (!OrthancAvailability.IsAvailable)
        {
            Skip = OrthancAvailability.SkipReason;
        }
    }
}

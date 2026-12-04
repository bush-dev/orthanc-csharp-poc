using Microsoft.Extensions.Configuration;
using OrthancCsharpPoc.Configuration;
using OrthancCsharpPoc.Orthanc;

static string? ArgValue(string[] args, string name)
{
    for (var i = 0; i < args.Length - 1; i++)
    {
        if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
        {
            return args[i + 1];
        }
    }

    return null;
}

static bool HasFlag(string[] args, string name)
    => args.Any(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));

static void PrintHelp()
{
    Console.WriteLine(
        """
        OrthancCsharpPoc — C# HttpClient demo against Orthanc REST (port 8042)

        Usage:
          dotnet run --project src/OrthancCsharpPoc [-- --base-url URL] [--study-id ID] [--anonymize]
          OrthancCsharpPoc [--base-url URL] [--study-id ID] [--anonymize] [--help]

        Options:
          --base-url URL   Orthanc base URL (default: http://localhost:8042 or appsettings/ORTHANC__BASEURL)
          --study-id ID    Orthanc study UUID for metadata / anonymize
          --anonymize      POST /studies/{id}/anonymize (requires --study-id or uses first study)
          --help           Show this help

        Environment (overrides appsettings.json):
          Orthanc__BaseUrl, Orthanc__Username, Orthanc__Password
        """);
}

if (HasFlag(args, "--help") || HasFlag(args, "-h"))
{
    PrintHelp();
    return 0;
}

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables()
    .Build();

var options = new OrthancOptions();
configuration.GetSection(OrthancOptions.SectionName).Bind(options);

var baseUrlOverride = ArgValue(args, "--base-url");
if (!string.IsNullOrWhiteSpace(baseUrlOverride))
{
    options.BaseUrl = baseUrlOverride;
}

Console.WriteLine($"Orthanc base URL: {options.BaseUrl}");
Console.WriteLine();

using var client = new OrthancClient(options);

try
{
    Console.WriteLine("=== GET /system ===");
    Console.WriteLine(await client.GetSystemAsync());
    Console.WriteLine();

    var patients = await client.ListPatientsAsync();
    var studies = await client.ListStudiesAsync();
    var series = await client.ListSeriesAsync();
    var instances = await client.ListInstancesAsync();

    Console.WriteLine($"Patients : {patients.Count}");
    Console.WriteLine($"Studies  : {studies.Count}");
    Console.WriteLine($"Series   : {series.Count}");
    Console.WriteLine($"Instances: {instances.Count}");
    Console.WriteLine();

    if (patients.Count > 0)
    {
        Console.WriteLine("Patient IDs (Orthanc): " + string.Join(", ", patients.Take(10)) + (patients.Count > 10 ? "…" : ""));
    }

    if (studies.Count > 0)
    {
        Console.WriteLine("Study IDs (Orthanc):   " + string.Join(", ", studies.Take(10)) + (studies.Count > 10 ? "…" : ""));
    }

    Console.WriteLine();

    var studyId = ArgValue(args, "--study-id");
    if (string.IsNullOrWhiteSpace(studyId) && studies.Count > 0)
    {
        studyId = studies[0];
    }

    if (!string.IsNullOrWhiteSpace(studyId))
    {
        Console.WriteLine($"=== GET /studies/{studyId} ===");
        Console.WriteLine(await client.GetStudyAsync(studyId));
        Console.WriteLine();

        Console.WriteLine($"=== GET /studies/{studyId}/metadata ===");
        Console.WriteLine(await client.GetStudyMetadataAsync(studyId));
        Console.WriteLine();

        if (HasFlag(args, "--anonymize"))
        {
            Console.WriteLine($"=== POST /studies/{studyId}/anonymize (research profile) ===");
            Console.WriteLine(await client.AnonymizeStudyAsync(studyId));
            Console.WriteLine();
            Console.WriteLine("Note: anonymize creates a new Orthanc study with synthetic identifiers (no PHI in this PoC).");
        }
    }
    else
    {
        Console.WriteLine("No studies in Orthanc yet. Upload sample DICOM (anonymized) or skip metadata/anonymize demos.");
        Console.WriteLine("Example after upload: dotnet run --project src/OrthancCsharpPoc -- --anonymize");
    }

    Console.WriteLine();
    Console.WriteLine("Hospital/native DICOM path (INFINITT): see stubs/FoDicomHospitalPath.Stub.cs — not implemented here.");
    return 0;
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine("HTTP error talking to Orthanc:");
    Console.Error.WriteLine(ex.Message);
    Console.Error.WriteLine("Is Orthanc running? Try: docker compose up -d");
    return 1;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex);
    return 1;
}

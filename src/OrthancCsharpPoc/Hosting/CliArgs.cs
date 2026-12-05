namespace OrthancCsharpPoc.Hosting;

/// <summary>Minimal CLI flags for the console demo host.</summary>
public sealed record CliArgs(
    string? BaseUrl,
    string? StudyId,
    string? UploadPath,
    string? WriteSampleDicomPath,
    bool Anonymize,
    bool Help)
{
    public static CliArgs Parse(string[] args)
    {
        string? baseUrl = null;
        string? studyId = null;
        string? uploadPath = null;
        string? writeSampleDicomPath = null;
        var anonymize = false;
        var help = false;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (IsFlag(arg, "--help") || IsFlag(arg, "-h"))
            {
                help = true;
            }
            else if (IsFlag(arg, "--anonymize"))
            {
                anonymize = true;
            }
            else if (IsFlag(arg, "--base-url") && i + 1 < args.Length)
            {
                baseUrl = args[++i];
            }
            else if (IsFlag(arg, "--study-id") && i + 1 < args.Length)
            {
                studyId = args[++i];
            }
            else if (IsFlag(arg, "--upload") && i + 1 < args.Length)
            {
                uploadPath = args[++i];
            }
            else if (IsFlag(arg, "--write-sample-dicom") && i + 1 < args.Length)
            {
                writeSampleDicomPath = args[++i];
            }
        }

        return new CliArgs(baseUrl, studyId, uploadPath, writeSampleDicomPath, anonymize, help);
    }

    public static void PrintHelp()
    {
        Console.WriteLine(
            """
            OrthancCsharpPoc — klient Orthanc REST (HttpClient, port 8042)

            Użycie:
              dotnet run --project src/OrthancCsharpPoc -- [opcje]

            Opcje:
              --base-url URL              Bazowy URL Orthanca (domyślnie: http://localhost:8042)
              --study-id ID               UUID badania Orthanc (metadane / anonimizacja)
              --upload PATH.dcm           POST /instances — wgraj plik DICOM
              --write-sample-dicom PATH   Zapisz syntetyczny DICOM (fo-dicom, bez PHI)
              --anonymize                 POST /studies/{id}/anonymize
              --help                      Pomoc

            Przykłady:
              dotnet run --project src/OrthancCsharpPoc -- --write-sample-dicom /tmp/sample.dcm
              dotnet run --project src/OrthancCsharpPoc -- --upload /tmp/sample.dcm --anonymize

            Konfiguracja (appsettings / env):
              Orthanc__BaseUrl, Orthanc__Username, Orthanc__Password
            """);
    }

    private static bool IsFlag(string value, string name)
        => string.Equals(value, name, StringComparison.OrdinalIgnoreCase);
}

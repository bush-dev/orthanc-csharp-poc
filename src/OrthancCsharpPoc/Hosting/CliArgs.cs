namespace OrthancCsharpPoc.Hosting;

/// <summary>Minimal CLI flags for the console demo host.</summary>
public sealed record CliArgs(
    string? BaseUrl,
    string? StudyId,
    bool Anonymize,
    bool Help)
{
    public static CliArgs Parse(string[] args)
    {
        string? baseUrl = null;
        string? studyId = null;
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
        }

        return new CliArgs(baseUrl, studyId, anonymize, help);
    }

    public static void PrintHelp()
    {
        Console.WriteLine(
            """
            OrthancCsharpPoc — klient Orthanc REST (HttpClient, port 8042)

            Użycie:
              dotnet run --project src/OrthancCsharpPoc [-- --base-url URL] [--study-id ID] [--anonymize]

            Opcje:
              --base-url URL   Bazowy URL Orthanca (domyślnie: http://localhost:8042)
              --study-id ID    UUID badania Orthanc (metadane / anonimizacja)
              --anonymize      POST /studies/{id}/anonymize
              --help           Pomoc

            Konfiguracja (appsettings / env):
              Orthanc__BaseUrl, Orthanc__Username, Orthanc__Password
            """);
    }

    private static bool IsFlag(string value, string name)
        => string.Equals(value, name, StringComparison.OrdinalIgnoreCase);
}

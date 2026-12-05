using System.Text.Json;
using Microsoft.Extensions.Options;
using OrthancCsharpPoc.Configuration;
using OrthancCsharpPoc.Dicom;
using OrthancCsharpPoc.Orthanc;

namespace OrthancCsharpPoc.Hosting;

/// <summary>Console orchestration over <see cref="IOrthancClient"/>.</summary>
public sealed class DemoRunner
{
    private static readonly JsonSerializerOptions PrettyJson = new() { WriteIndented = true };

    private readonly IOrthancClient _client;
    private readonly OrthancOptions _options;

    public DemoRunner(IOrthancClient client, IOptions<OrthancOptions> options)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<int> RunAsync(CliArgs cli, CancellationToken cancellationToken = default)
    {
        Console.WriteLine($"Orthanc base URL: {_options.BaseUrl}");
        Console.WriteLine();

        try
        {
            if (!string.IsNullOrWhiteSpace(cli.WriteSampleDicomPath))
            {
                Console.WriteLine($"=== fo-dicom: zapis syntetycznego DICOM → {cli.WriteSampleDicomPath} ===");
                Console.WriteLine(FoDicomLocalDemo.ScopeNote);
                await FoDicomLocalDemo
                    .WriteSyntheticSecondaryCaptureAsync(cli.WriteSampleDicomPath, cancellationToken)
                    .ConfigureAwait(false);
                Console.WriteLine("Zapisano (bez PHI).");
                Console.WriteLine();
            }

            if (!string.IsNullOrWhiteSpace(cli.UploadPath))
            {
                if (!File.Exists(cli.UploadPath))
                {
                    Console.Error.WriteLine($"Nie znaleziono pliku DICOM: {cli.UploadPath}");
                    return 1;
                }

                Console.WriteLine($"=== POST /instances ← {cli.UploadPath} ===");
                await using var stream = File.OpenRead(cli.UploadPath);
                var upload = await _client.UploadInstanceAsync(stream, cancellationToken).ConfigureAwait(false);
                Console.WriteLine(Pretty(upload));
                Console.WriteLine();

                if (string.IsNullOrWhiteSpace(cli.StudyId)
                    && upload.TryGetProperty("ParentStudy", out var parentStudy)
                    && parentStudy.ValueKind == JsonValueKind.String)
                {
                    cli = cli with { StudyId = parentStudy.GetString() };
                }
            }

            Console.WriteLine("=== GET /system ===");
            var system = await _client.GetSystemAsync(cancellationToken).ConfigureAwait(false);
            Console.WriteLine(JsonSerializer.Serialize(system, PrettyJson));
            Console.WriteLine();

            var patients = await _client.ListPatientsAsync(cancellationToken).ConfigureAwait(false);
            var studies = await _client.ListStudiesAsync(cancellationToken).ConfigureAwait(false);
            var series = await _client.ListSeriesAsync(cancellationToken).ConfigureAwait(false);
            var instances = await _client.ListInstancesAsync(cancellationToken).ConfigureAwait(false);

            Console.WriteLine($"Patients : {patients.Count}");
            Console.WriteLine($"Studies  : {studies.Count}");
            Console.WriteLine($"Series   : {series.Count}");
            Console.WriteLine($"Instances: {instances.Count}");
            Console.WriteLine();

            if (patients.Count > 0)
            {
                Console.WriteLine(
                    "Patient IDs (Orthanc): "
                    + string.Join(", ", patients.Take(10))
                    + (patients.Count > 10 ? "…" : ""));
            }

            if (studies.Count > 0)
            {
                Console.WriteLine(
                    "Study IDs (Orthanc):   "
                    + string.Join(", ", studies.Take(10))
                    + (studies.Count > 10 ? "…" : ""));
            }

            Console.WriteLine();

            var studyId = cli.StudyId;
            if (string.IsNullOrWhiteSpace(studyId) && studies.Count > 0)
            {
                studyId = studies[0];
            }

            if (!string.IsNullOrWhiteSpace(studyId))
            {
                Console.WriteLine($"=== GET /studies/{studyId} ===");
                Console.WriteLine(Pretty(
                    await _client.GetStudyAsync(studyId, cancellationToken).ConfigureAwait(false)));
                Console.WriteLine();

                Console.WriteLine($"=== GET /studies/{studyId}/metadata ===");
                Console.WriteLine(Pretty(
                    await _client.GetStudyMetadataAsync(studyId, cancellationToken).ConfigureAwait(false)));
                Console.WriteLine();

                if (cli.Anonymize)
                {
                    Console.WriteLine($"=== POST /studies/{studyId}/anonymize (research profile) ===");
                    Console.WriteLine(Pretty(
                        await _client.AnonymizeStudyAsync(studyId, cancellationToken: cancellationToken)
                            .ConfigureAwait(false)));
                    Console.WriteLine();
                    Console.WriteLine(
                        "Uwaga: anonimizacja tworzy nowe badanie Orthanc z syntetycznymi identyfikatorami (bez PHI w tym PoC).");
                }
            }
            else
            {
                Console.WriteLine(
                    "Brak badań w Orthancu. Wgraj DICOM albo wygeneruj przykładowy plik:");
                Console.WriteLine(
                    "  dotnet run --project src/OrthancCsharpPoc -- --write-sample-dicom /tmp/sample.dcm");
                Console.WriteLine(
                    "  dotnet run --project src/OrthancCsharpPoc -- --upload /tmp/sample.dcm --anonymize");
            }

            Console.WriteLine();
            Console.WriteLine(
                "Ścieżka szpitalna / natywny DICOM (INFINITT): tylko notatka w stubs/FoDicomHospitalPath.Stub.cs — niezaimplementowane.");
            Console.WriteLine(
                "fo-dicom w tym PoC: lokalny syntetyczny DICOM (Dicom/FoDicomLocalDemo.cs), nie klient PACS.");
            return 0;
        }
        catch (HttpRequestException ex)
        {
            Console.Error.WriteLine("Błąd HTTP przy rozmowie z Orthancem:");
            Console.Error.WriteLine(ex.Message);
            Console.Error.WriteLine("Czy Orthanc działa? Spróbuj: docker compose up -d");
            return 1;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Console.Error.WriteLine("Anulowano.");
            return 130;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    private static string Pretty(JsonElement element)
        => JsonSerializer.Serialize(element, PrettyJson);
}

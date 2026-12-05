# Orthanc C# PoC

Mały proof-of-concept: **C# (.NET 8) + Orthanc REST** przez `HttpClient` (port **8042**).

## Cel

- Pokazać, że klient w C# może wygodnie czytać Orthanc po HTTP/JSON.
- Wylistować pacjentów / badania / serie / instancje oraz pobrać metadane badania.
- Wgrać DICOM (`POST /instances`) i wywołać `POST /studies/{id}/anonymize` pod magazyn badawczy **bez PHI**.
- Pokazać minimalne użycie **fo-dicom** (syntetyczny plik lokalnie) — bez integracji INFINITT / PACS.

**To repozytorium nie zawiera prawdziwych danych pacjentów.**

## Wymagania

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Docker + Docker Compose (do lokalnego Orthanca; obraz `orthancteam/orthanc` jest multi-arch, także Apple Silicon)

## Szybki start

```bash
# 1. Orthanc lokalnie (HTTP 8042, DICOM 4242)
docker compose up -d

# 2. Zbuduj i uruchom klienta
dotnet build
dotnet run --project src/OrthancCsharpPoc

# 3. Syntetyczny DICOM (fo-dicom) + upload + anonimizacja
dotnet run --project src/OrthancCsharpPoc -- --write-sample-dicom /tmp/sample.dcm
dotnet run --project src/OrthancCsharpPoc -- --upload /tmp/sample.dcm --anonymize

# 4. Testy (unit zawsze; e2e skip, jeśli Orthanc nie działa na :8042)
dotnet test
```

### Upload — jak uruchomić

```bash
# sam upload istniejącego pliku .dcm
dotnet run --project src/OrthancCsharpPoc -- --upload /ścieżka/do/pliku.dcm

# wygeneruj przykładowy (bez PHI), potem wgraj i zanonimizuj
dotnet run --project src/OrthancCsharpPoc -- --write-sample-dicom /tmp/sample.dcm
dotnet run --project src/OrthancCsharpPoc -- --upload /tmp/sample.dcm --anonymize
```

Konfiguracja URL:

| Źródło | Przykład |
|--------|----------|
| Domyślnie | `http://localhost:8042` |
| `appsettings.json` | `"Orthanc": { "BaseUrl": "..." }` |
| Zmienna środowiska | `Orthanc__BaseUrl=http://host:8042` |
| CLI | `--base-url http://host:8042` |

Opcjonalne basic-auth: `Orthanc__Username` / `Orthanc__Password` (nie commituj sekretów).

## Struktura

```
src/OrthancCsharpPoc/
  Program.cs                         # host Generic Host + DI
  Configuration/OrthancOptions.cs    # options pattern (URL / auth)
  DependencyInjection/               # AddOrthancClient (typed HttpClient)
  Orthanc/
    IOrthancClient.cs                # kontrakt API (w tym UploadInstanceAsync)
    OrthancClient.cs                 # implementacja HttpClient
    Models/                          # DTO (np. /system)
    Anonymization/                   # AnonymizeRequest + profile
  Dicom/
    FoDicomLocalDemo.cs              # syntetyczny DICOM (fo-dicom), bez PACS
  Hosting/
    CliArgs.cs                       # flagi CLI (--upload, --write-sample-dicom, …)
    DemoRunner.cs                    # orkiestracja konsoli
tests/
  OrthancCsharpPoc.UnitTests/        # xUnit + mock HttpMessageHandler
  OrthancCsharpPoc.E2ETests/         # e2e vs lokalny Orthanc (skip gdy down)
stubs/FoDicomHospitalPath.Stub.cs    # notatka o ścieżce szpitalnej (niekompilowana)
docker-compose.yml                   # lokalny Orthanc (multi-arch)
```

Rejestracja: `IHttpClientFactory` + typed client `IOrthancClient` / `OrthancClient`, walidacja `OrthancOptions` przy starcie, `CancellationToken` w całym łańcuchu async.

## Co robi klient

1. Opcjonalnie `POST /instances` (`--upload`)
2. `GET /system`
3. Listy: `GET /patients`, `/studies`, `/series`, `/instances`
4. `GET /studies/{id}` oraz `GET /studies/{id}/metadata`
5. Opcjonalnie `POST /studies/{id}/anonymize` z profilem badawczym (`Keep` / `Replace`)

## fo-dicom

- **W PoC:** `FoDicomLocalDemo` + CLI `--write-sample-dicom` — lokalny, syntetyczny Secondary Capture (bez PHI).
- **Poza zakresem:** INFINITT / natywny C-FIND / C-STORE — tylko notatka w `stubs/FoDicomHospitalPath.Stub.cs`. Orthanc REST zostaje ścieżką badawczą / magazynową.

## Licencja

MIT — zobacz `LICENSE`.

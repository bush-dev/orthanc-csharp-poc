# Orthanc C# PoC

Mały proof-of-concept: **C# (.NET 8) + Orthanc REST** przez `HttpClient` (port **8042**).

## Cel

- Pokazać, że klient w C# może wygodnie czytać Orthanc po HTTP/JSON.
- Wylistować pacjentów / badania / serie / instancje oraz pobrać metadane badania.
- Wywołać (lub jasno udokumentować) `POST /studies/{id}/anonymize` pod magazyn badawczy **bez PHI**.
- Oddzielić ścieżkę szpitalną (fo-dicom / INFINITT) — tylko krótka notatka + opcjonalny stub, bez pełnej implementacji.

**To repozytorium nie zawiera prawdziwych danych pacjentów.**

## Wymagania

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Docker + Docker Compose (do lokalnego Orthanca)

## Szybki start

```bash
# 1. Orthanc lokalnie (HTTP 8042, DICOM 4242)
docker compose up -d

# 2. Zbuduj i uruchom klienta
dotnet build
dotnet run --project src/OrthancCsharpPoc

# 3. Po wgraniu przykładowego DICOM (już zanonimizowanego) — metadane + anonimizacja
dotnet run --project src/OrthancCsharpPoc -- --anonymize

# 4. Testy (unit zawsze; e2e skip, jeśli Orthanc nie działa na :8042)
dotnet test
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
    IOrthancClient.cs                # kontrakt API
    OrthancClient.cs                 # implementacja HttpClient
    Models/                          # DTO (np. /system)
    Anonymization/                   # AnonymizeRequest + profile
  Hosting/
    CliArgs.cs                       # flagi CLI
    DemoRunner.cs                    # orkiestracja konsoli
stubs/FoDicomHospitalPath.Stub.cs    # notatka o fo-dicom (niekompilowana)
docker-compose.yml                   # lokalny Orthanc
```

Rejestracja: `IHttpClientFactory` + typed client `IOrthancClient` / `OrthancClient`, walidacja `OrthancOptions` przy starcie, `CancellationToken` w całym łańcuchu async.

## Co robi klient

1. `GET /system`
2. Listy: `GET /patients`, `/studies`, `/series`, `/instances`
3. `GET /studies/{id}` oraz `GET /studies/{id}/metadata`
4. Opcjonalnie `POST /studies/{id}/anonymize` z profilem badawczym (`Keep` / `Replace`) — patrz `AnonymizationProfiles.cs`

## fo-dicom (ścieżka szpitalna)

INFINITT / natywny DICOM zwykle idzie przez **fo-dicom**. Ten PoC tego nie implementuje — jest tylko komentarz i plik `stubs/FoDicomHospitalPath.Stub.cs`. Orthanc REST zostaje ścieżką badawczą / magazynową.

## Licencja

MIT — zobacz `LICENSE`.

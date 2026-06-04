# Demo Factory — Automated PPT Narration & Timing Orchestration

**ITC Enterprise Solution | SDL WBS Implementation**  
Built on: Azure Speech · Power Platform · Dataverse · OpenXML · .NET 8

---

## Solution Architecture

```
DemoFactory.Solution
├── DemoFactory.Core          → Domain models + interfaces
├── DemoFactory.Services      → SSML, TTS, Timing, PowerPoint, Orchestration
├── DemoFactory.Api           → ASP.NET Core Web API (entry point)
├── DemoFactory.Functions     → Azure Functions isolated worker (timing extraction)
├── DemoFactory.Data          → Dataverse integration
├── DemoFactory.Infrastructure→ Azure Key Vault + Blob Storage
└── DemoFactory.CLI           → VS Code console runner / local dev tool
```

---

## Pipeline Flow (WBS Phases 4.1 → 4.7)

```
Upload PPTX/Script
      ↓
[4.1] Extract script per slide (Open XML)
      ↓
[4.2] Generate SSML with <bookmark> cues
      ↓
[4.3] Azure TTS → MP3 audio per slide
      ↓
[4.4] Azure Function → capture bookmark offsets → seconds
      ↓
[4.5] Store TimingMap in Dataverse
      ↓
[4.6] Power Automate / OrchestrationService coordinates flow
      ↓
[4.7] Apply animation delays to PPTX (Open XML)
```

---

## Prerequisites

| Tool | Version |
|------|---------|
| .NET SDK | 8.0+ |
| Azure Speech resource | any region |
| Azure Storage Account | for audio blobs |
| Azure Functions Core Tools | v4 |
| Power Platform environment | Dataverse enabled |

---

## Quick Start

### 1. Configure Secrets

Use .NET User Secrets (never commit real keys):

```bash
cd DemoFactory.Api
dotnet user-secrets set "Azure:SpeechKey" "<your-key>"
dotnet user-secrets set "Azure:SpeechRegion" "eastus"
dotnet user-secrets set "Azure:StorageConnectionString" "<conn-string>"
dotnet user-secrets set "Dataverse:ConnectionString" "<dataverse-conn>"
```

### 2. Run the API

```bash
cd DemoFactory.Api
dotnet run
# Swagger UI → https://localhost:5001/swagger
```

### 3. Run the CLI (local dev / simulation)

```bash
cd DemoFactory.CLI
dotnet run [optional-path-to.pptx]
```

### 4. Deploy the Azure Function

```bash
cd DemoFactory.Functions
func start          # local test
func azure functionapp publish <app-name>
```

---

## API Endpoints

| Method | Route | Description |
|--------|-------|-------------|
| POST | `/api/pipeline/run` | Run full narration pipeline for a DemoDeck |
| POST | `/api/slides/extract-script` | Extract script blocks from a PPTX |
| POST | `/api/slides/generate-ssml` | Generate SSML for a single Slide |

### Example — Run Pipeline

```json
POST /api/pipeline/run
{
  "name": "Q2 Sales Demo",
  "pptxPath": "C:\\demos\\q2-sales.pptx",
  "slides": []
}
```

---

## Dataverse Schema

Table: `itc_slidetiming`

| Column | Type | Description |
|--------|------|-------------|
| `itc_slideid` | Text | Slide identifier (e.g. `deck1_slide2`) |
| `itc_cuetimings` | Multiline Text | JSON: `{ "title": 0.5, "point1": 2.0 }` |
| `itc_audiofilereference` | URL | Azure Blob URI of the MP3 |

---

## Azure Function Contract

**POST** `/api/timing/extract`

Request:
```json
{
  "slideId": "slide1",
  "bookmarkEvents": [
    { "bookmarkName": "slide1_title", "audioOffset": 5000000 },
    { "bookmarkName": "slide1_point1", "audioOffset": 20000000 }
  ]
}
```

Response (`TimingMap`):
```json
{
  "slideId": "slide1",
  "cueTimings": {
    "slide1_title": 0.5,
    "slide1_point1": 2.0
  }
}
```

> `audioOffset` is in 100-nanosecond ticks (Azure Speech SDK format).

---

## Security Notes

- Secrets are never stored in `appsettings.json` — use **Azure Key Vault** in production and **.NET User Secrets** locally.
- Azure services use **`DefaultAzureCredential`** (Managed Identity in Azure, developer identity locally).
- The Azure Function uses `AuthorizationLevel.Function` — requires a function key in production calls.

---

## WBS → Component Mapping

| WBS Phase | C# Component |
|-----------|-------------|
| 1. Initiation | `DemoDeck`, `DeckStatus` |
| 2. Requirements (FDD) | `IServices.cs` interfaces |
| 3. Design (TDD) | Core models + service contracts |
| 4.1 Script Processing | `PowerPointService.ExtractScriptAsync` |
| 4.2 SSML Generator | `SsmlService` |
| 4.3 Azure TTS | `SpeechService` |
| 4.4 Timing Extraction | `ExtractTimingFunction` (Azure Functions) |
| 4.5 Dataverse Storage | `DataverseService` |
| 4.6 Orchestration | `OrchestrationService` |
| 4.7 PPT Automation | `PowerPointService.ApplyTimings` |
| 5–6. Integration & Testing | API endpoints + CLI runner |
| 7. Deployment | Azure Functions + ASP.NET Core API |
| 8. Operations | Logging throughout all services |
| 9. Infrastructure | `KeyVaultSecretProvider`, `BlobAudioStorageService` |

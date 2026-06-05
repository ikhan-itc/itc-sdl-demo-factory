# SDL Demo Factory

**Automated PPTX → Narrated MP4 Pipeline**

Upload a PowerPoint presentation and get a fully narrated video with subtitles — powered by Neural TTS, FFmpeg, and PowerPoint COM automation.

## Architecture

```
SDL Demo Factory/
├── backend/          .NET 10 Azure Function App (Isolated Worker)
│   ├── Functions/    HTTP trigger functions (Pipeline, Slides, Media)
│   ├── Services/     Speech, Video export, Pipeline orchestration
│   └── Models/       Domain models
└── frontend/         React 19 + Vite + TypeScript
    └── src/
        ├── pages/    Landing, Dashboard, Pipeline, Slides, SSML, Video, Settings
        └── components/  Sidebar layout
```

## Getting Started

### Backend (Function App)

```bash
cd backend
dotnet build
func start
```

Runs on `http://localhost:7071`

### Frontend (React)

```bash
cd frontend
npm install
npm run dev
```

Runs on `http://localhost:5173` with API proxy to backend.

## Pipeline Flow

1. **Upload PPTX** — Upload or specify path to PowerPoint file
2. **Extract Script** — Parse slides, titles, bullets, speaker notes via OpenXML
3. **Generate Speech** — Neural TTS (edge-tts) with SAPI fallback
4. **Render Video** — FFmpeg + PowerPoint COM slide export → MP4
5. **Subtitles** — Auto-generated SRT synced to narration
6. **Audio Normalization** — EBU R128 loudnorm at -16 LUFS

## API Endpoints

| Method | Route | Description |
|--------|-------|-------------|
| POST | `/api/pipeline/run` | Run full pipeline |
| POST | `/api/pipeline/upload` | Upload PPTX file |
| POST | `/api/slides/extract-script` | Extract script from PPTX |
| POST | `/api/slides/generate-ssml` | Generate SSML from slide |
| GET | `/api/media/{path}` | Serve output files |

## Tech Stack

- **Backend**: .NET 10, Azure Functions v4 Isolated Worker
- **Frontend**: React 19, Vite 8, TypeScript
- **TTS**: Microsoft Edge Neural TTS (en-US-AriaNeural)
- **Video**: FFmpeg (libx264, AAC), PowerPoint COM
- **PPTX**: DocumentFormat.OpenXml 3.1.0

## Requirements

- .NET 10 SDK
- Node.js 20+
- FFmpeg (auto-detected via WinGet/PATH)
- edge-tts (`pip install edge-tts`)
- Microsoft PowerPoint (optional, for COM slide export)

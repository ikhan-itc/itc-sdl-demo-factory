const API_BASE = '/api';

export interface DemoDeck {
  deckId?: string;
  name: string;
  pptxPath: string;
  slides: SlideData[];
  outputVideoPath?: string;
}

export interface SlideData {
  slideId: string;
  title?: string;
  bulletPoints: string[];
  script?: string;
  slideNumber: number;
  speakerNotes?: string;
}

export interface PipelineResult {
  success: boolean;
  message: string;
  outputPath?: string;
  subtitlePath?: string;
  errors: string[];
}

export interface ScriptBlock {
  slideId: string;
  titleText: string;
  bulletPoints: string[];
  transitionCues: string[];
  narrationText: string;
}

export async function runPipeline(deck: DemoDeck): Promise<PipelineResult> {
  const res = await fetch(`${API_BASE}/pipeline/run`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(deck),
  });
  if (!res.ok) throw new Error(`Pipeline failed: ${res.statusText}`);
  return res.json();
}

export async function uploadFile(file: File): Promise<{ path: string; fileName: string; size: number }> {
  const formData = new FormData();
  formData.append('file', file);
  const res = await fetch(`${API_BASE}/pipeline/upload`, {
    method: 'POST',
    body: formData,
  });
  if (!res.ok) throw new Error(`Upload failed: ${res.statusText}`);
  return res.json();
}

export async function extractScript(pptxPath: string): Promise<ScriptBlock[]> {
  const res = await fetch(`${API_BASE}/slides/extract-script`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ pptxPath }),
  });
  if (!res.ok) throw new Error(`Extract failed: ${res.statusText}`);
  return res.json();
}

export async function generateSsml(slide: SlideData): Promise<string> {
  const res = await fetch(`${API_BASE}/slides/generate-ssml`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(slide),
  });
  if (!res.ok) throw new Error(`SSML generation failed: ${res.statusText}`);
  const data = await res.json();
  return data.ssml;
}

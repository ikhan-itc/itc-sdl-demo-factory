const rawApiBase = import.meta.env.VITE_API_BASE_URL?.trim();
const normalizedApiHost = rawApiBase
  ? rawApiBase.replace(/\/+$/, '').replace(/\/api$/i, '')
  : '';
const API_BASE = normalizedApiHost ? `${normalizedApiHost}/api` : '/api';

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

export async function startPipeline(deck: DemoDeck): Promise<{ deckId: string; accepted: boolean }> {
  const res = await fetch(`${API_BASE}/pipeline/run`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(deck),
  });
  if (!res.ok) throw new Error(`Pipeline failed to start: ${res.statusText}`);
  return res.json();
}

export async function getPipelineResult(deckId: string): Promise<PipelineResult | null> {
  const res = await fetch(`${API_BASE}/pipeline/result/${encodeURIComponent(deckId)}`);
  if (res.status === 204) return null;
  if (!res.ok) throw new Error(`Result fetch failed: ${res.statusText}`);
  return res.json();
}

export interface ProgressData {
  percent: number;
  step: string;
  message: string;
}

export async function getProgress(deckId: string): Promise<ProgressData> {
  const res = await fetch(`${API_BASE}/pipeline/progress/${encodeURIComponent(deckId)}`);
  if (!res.ok) return { percent: 0, step: 'Unknown', message: 'No data' };
  return res.json();
}

export function getMediaUrl(filePath: string): string {
  // Convert absolute Windows path to relative media URL
  // The ServeMedia endpoint serves from LocalAppData/DemoFactory/ and TempPath
  const normalized = filePath.replace(/\\\\/g, '/').replace(/\\/g, '/');
  // Extract path after DemoFactory/ (e.g. "uploads/timestamp_file.mp4")
  const marker = 'DemoFactory/';
  const idx = normalized.lastIndexOf(marker);
  if (idx >= 0) {
    const relative = normalized.substring(idx + marker.length);
    return `${API_BASE}/media/${encodeURIComponent(relative).replace(/%2F/g, '/')}`;
  }
  // Fallback: use filename only
  const fileName = normalized.split('/').pop() || '';
  return `${API_BASE}/media/uploads/${encodeURIComponent(fileName)}`;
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

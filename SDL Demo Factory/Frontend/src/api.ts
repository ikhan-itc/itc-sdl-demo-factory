const rawApiBase = import.meta.env.VITE_API_BASE_URL?.trim();
const normalizedApiHost = rawApiBase
  ? rawApiBase.replace(/\/+$/, '').replace(/\/api$/i, '')
  : '';
const API_BASE = normalizedApiHost ? `${normalizedApiHost}/api` : '/api';

const TOKEN_KEY = 'df_token';
export function getToken(): string | null { return localStorage.getItem(TOKEN_KEY); }
export function setToken(t: string): void { localStorage.setItem(TOKEN_KEY, t); }
export function clearToken(): void { localStorage.removeItem(TOKEN_KEY); }
function authHeaders(extra: Record<string, string> = {}): Record<string, string> {
  const t = getToken();
  return t ? { ...extra, Authorization: `Bearer ${t}` } : extra;
}

export interface AuthResult {
  success: boolean;
  message: string;
  token?: string;
  userId?: string;
  email?: string;
  displayName?: string;
  requiresVerification?: boolean;
}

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
    headers: authHeaders({ 'Content-Type': 'application/json' }),
    body: JSON.stringify(deck),
  });
  if (!res.ok) throw new Error(`Pipeline failed to start: ${res.statusText}`);
  return res.json();
}

export async function getPipelineResult(deckId: string): Promise<PipelineResult | null> {
  const res = await fetch(`${API_BASE}/pipeline/result/${encodeURIComponent(deckId)}`, { headers: authHeaders() });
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
  const res = await fetch(`${API_BASE}/pipeline/progress/${encodeURIComponent(deckId)}`, { headers: authHeaders() });
  if (!res.ok) return { percent: 0, step: 'Unknown', message: 'No data' };
  return res.json();
}

export function getMediaUrl(filePath: string): string {
  // Full URL (e.g. Data Lake SAS URL) — use as-is.
  if (/^https?:\/\//i.test(filePath)) return filePath;
  // Convert absolute Windows path to relative media URL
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
  // 1. Get a short-lived write URL straight to storage (bypasses the function request-size limit).
  const res = await fetch(`${API_BASE}/pipeline/upload-url`, {
    method: 'POST',
    headers: authHeaders({ 'Content-Type': 'application/json' }),
    body: JSON.stringify({ fileName: file.name }),
  });
  if (!res.ok) throw new Error(`Could not start upload: ${res.statusText}`);
  const { uploadUrl, path } = await res.json();

  // 2. Upload the file directly to the Data Lake.
  const put = await fetch(uploadUrl, {
    method: 'PUT',
    headers: { 'x-ms-blob-type': 'BlockBlob', 'Content-Type': file.type || 'application/octet-stream' },
    body: file,
  });
  if (!put.ok) throw new Error(`Upload failed (${put.status})`);

  return { path, fileName: file.name, size: file.size };
}

export async function extractScript(pptxPath: string): Promise<ScriptBlock[]> {
  const res = await fetch(`${API_BASE}/slides/extract-script`, {
    method: 'POST',
    headers: authHeaders({ 'Content-Type': 'application/json' }),
    body: JSON.stringify({ pptxPath }),
  });
  if (!res.ok) throw new Error(`Extract failed: ${res.statusText}`);
  return res.json();
}

export async function generateSsml(slide: SlideData): Promise<string> {
  const res = await fetch(`${API_BASE}/slides/generate-ssml`, {
    method: 'POST',
    headers: authHeaders({ 'Content-Type': 'application/json' }),
    body: JSON.stringify(slide),
  });
  if (!res.ok) throw new Error(`SSML generation failed: ${res.statusText}`);
  const data = await res.json();
  return data.ssml;
}

export async function registerUser(email: string, password: string, displayName?: string): Promise<AuthResult> {
  const res = await fetch(`${API_BASE}/auth/register`, {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password, displayName }),
  });
  return res.json();
}

export async function verifyEmail(email: string, code: string): Promise<AuthResult> {
  const res = await fetch(`${API_BASE}/auth/verify`, {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, code }),
  });
  return res.json();
}

export async function resendCode(email: string): Promise<AuthResult> {
  const res = await fetch(`${API_BASE}/auth/resend`, {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email }),
  });
  return res.json();
}

export async function loginUser(email: string, password: string): Promise<AuthResult> {
  const res = await fetch(`${API_BASE}/auth/login`, {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password }),
  });
  return res.json();
}

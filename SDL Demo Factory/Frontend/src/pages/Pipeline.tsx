import { useState, useRef, useEffect, useCallback } from 'react';
import { startPipeline, getPipelineResult, uploadFile, getProgress, getMediaUrl, type PipelineResult, type SlideData } from '../api';

const STEPS = [
  { key: 'script', icon: 'description', label: 'Script' },
  { key: 'ssml', icon: 'code', label: 'SSML' },
  { key: 'tts', icon: 'record_voice_over', label: 'TTS' },
  { key: 'timing', icon: 'timer', label: 'Timing' },
  { key: 'ppt', icon: 'slideshow', label: 'PPT' },
  { key: 'video', icon: 'movie', label: 'Video' },
];

const MAX_UPLOAD_MB = 400;
const MAX_UPLOAD_BYTES = MAX_UPLOAD_MB * 1024 * 1024;

export default function Pipeline() {
  const [name, setName] = useState('');
  const [sourceMode, setSourceMode] = useState<'upload' | 'path'>('upload');
  const [pptxPath, setPptxPath] = useState('');
  const [slides, setSlides] = useState<SlideData[]>([]);
  const [running, setRunning] = useState(false);
  const [currentStep, setCurrentStep] = useState(-1);
  const [result, setResult] = useState<PipelineResult | null>(null);
  const [output, setOutput] = useState('// Pipeline results will appear here after execution...');
  const [status, setStatus] = useState<'ready' | 'processing' | 'completed' | 'failed'>('ready');
  const fileRef = useRef<HTMLInputElement>(null);
  const [uploadedFileName, setUploadedFileName] = useState('');
  const [percent, setPercent] = useState(0);
  const [progressMsg, setProgressMsg] = useState('');
  const [videoUrl, setVideoUrl] = useState('');
  const [fileError, setFileError] = useState('');
  const pollRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const finalizedRef = useRef(false);
  const videoRef = useRef<HTMLDivElement>(null);

  const stopPolling = useCallback(() => {
    if (pollRef.current) { clearTimeout(pollRef.current); pollRef.current = null; }
  }, []);

  useEffect(() => {
    return () => stopPolling();
  }, [stopPolling]);

  useEffect(() => {
    if (videoUrl && videoRef.current) {
      setTimeout(() => videoRef.current?.scrollIntoView({ behavior: 'smooth', block: 'center' }), 300);
    }
  }, [videoUrl]);

  // Map step name to step index
  const stepIndex = (step: string) => {
    const map: Record<string, number> = { Script: 0, SSML: 1, TTS: 2, Timing: 3, PPT: 4, Video: 5, Done: 5 };
    return map[step] ?? -1;
  };

  const finalizeRun = (res: PipelineResult) => {
    setResult(res);
    setPercent(res.success ? 100 : 0);
    setCurrentStep(res.success ? 5 : -1);
    setStatus(res.success ? 'completed' : 'failed');
    setProgressMsg(res.success ? 'Complete!' : 'Failed');
    log(`[${new Date().toLocaleTimeString()}] ${res.success ? '✅' : '❌'} ${res.message}`);
    if (res.errors?.length) {
      res.errors.forEach(e => log(`[${new Date().toLocaleTimeString()}] ❌ ${e}`));
    }
    if (res.success && res.outputPath) {
      setVideoUrl(getMediaUrl(res.outputPath));
      log(`\nOutput: ${res.outputPath}`);
      if (res.subtitlePath) log(`Subtitles: ${res.subtitlePath}`);
    }
    setRunning(false);
  };

  const startPolling = (id: string) => {
    finalizedRef.current = false;
    const startTime = Date.now();
    const HARD_LIMIT_MS = 60 * 60 * 1000;   // absolute ceiling (60 min)
    const STALL_LIMIT_MS = 10 * 60 * 1000;  // give up only if progress is stuck this long
    const INTERVAL_MS = 3000;               // poll every 3s (no overlap — self-scheduling)
    let lastPercent = -1;
    let lastChangeAt = Date.now();
    let consecutiveErrors = 0;

    const finalizeOnce = (res: PipelineResult) => {
      if (finalizedRef.current) return;
      finalizedRef.current = true;
      stopPolling();
      finalizeRun(res);
    };

    const tick = async () => {
      let ready: PipelineResult | null = null;
      try {
        const p = await getProgress(id);
        consecutiveErrors = 0;
        setPercent(p.percent);
        setProgressMsg(p.message);
        const idx = stepIndex(p.step);
        if (idx >= 0) setCurrentStep(idx);
        if (p.percent !== lastPercent) { lastPercent = p.percent; lastChangeAt = Date.now(); }

        if (p.percent >= 100 || p.step === 'Done' || p.step === 'Failed') {
          ready = await getPipelineResult(id);
        }
      } catch {
        consecutiveErrors++;
      }

      if (ready) { finalizeOnce(ready); return; }
      if (finalizedRef.current) return;

      const elapsed = Date.now() - startTime;
      const sinceChange = Date.now() - lastChangeAt;

      // Hard ceiling: one last attempt to grab a finished result, then stop.
      if (elapsed >= HARD_LIMIT_MS) {
        try { const res = await getPipelineResult(id); if (res) { finalizeOnce(res); return; } } catch { /* ignore */ }
        finalizeOnce({
          success: false,
          message: 'Still rendering after 60 minutes. Large decks can keep processing in the background — check your Library shortly; the video may appear there.',
          errors: [],
        });
        return;
      }

      // Stalled: no progress change for a long time AND the server is unreachable.
      if (sinceChange >= STALL_LIMIT_MS && consecutiveErrors >= 5) {
        try { const res = await getPipelineResult(id); if (res) { finalizeOnce(res); return; } } catch { /* ignore */ }
        finalizeOnce({
          success: false,
          message: 'Lost contact with the server while rendering. The job may still finish — check your Library in a few minutes.',
          errors: [],
        });
        return;
      }

      pollRef.current = setTimeout(tick, INTERVAL_MS);
    };

    pollRef.current = setTimeout(tick, INTERVAL_MS);
  };

  const addSlide = () => {
    setSlides(prev => [...prev, {
      slideId: `slide_${prev.length + 1}`,
      title: '',
      bulletPoints: [''],
      script: '',
      slideNumber: prev.length + 1,
    }]);
  };

  const removeSlide = (i: number) => setSlides(prev => prev.filter((_, idx) => idx !== i));
  const updateSlide = (i: number, field: keyof SlideData, value: string) => {
    setSlides(prev => prev.map((s, idx) => idx === i ? { ...s, [field]: value } : s));
  };

  const log = (msg: string) => setOutput(prev => prev === '// Pipeline results will appear here after execution...' ? msg : prev + '\n' + msg);

  const handleRun = async () => {
    const id = crypto.randomUUID();
    setRunning(true);
    setResult(null);
    setOutput('');
    setCurrentStep(0);
    setStatus('processing');
    setPercent(0);
    setProgressMsg('Initializing...');
    setVideoUrl('');

    try {
      let path = pptxPath;

      if (sourceMode === 'upload' && fileRef.current?.files?.[0]) {
        const file = fileRef.current.files[0];
        if (file.size > MAX_UPLOAD_BYTES) {
          log(`[${new Date().toLocaleTimeString()}] ❌ File exceeds the ${MAX_UPLOAD_MB} MB limit`);
          setRunning(false); setStatus('failed'); return;
        }
        log(`[${new Date().toLocaleTimeString()}] Uploading PPTX file...`);
        const upload = await uploadFile(file);
        path = upload.path;
        setUploadedFileName(upload.fileName);
        log(`[${new Date().toLocaleTimeString()}] Uploaded: ${upload.fileName} (${(upload.size / 1024 / 1024).toFixed(1)} MB)`);
      }

      if (!path) {
        log(`[${new Date().toLocaleTimeString()}] ❌ No PPTX path specified`);
        setRunning(false);
        setStatus('failed');
        return;
      }

      log(`[${new Date().toLocaleTimeString()}] Starting pipeline...`);
      startPolling(id);

      await startPipeline({
        deckId: id,
        name: name || 'Demo',
        pptxPath: path,
        slides: slides.filter(s => s.title || s.script),
      });
      // Completion is handled by the polling loop (finalizeRun).
    } catch (err) {
      stopPolling();
      log(`[${new Date().toLocaleTimeString()}] ❌ Error: ${err instanceof Error ? err.message : err}`);
      setCurrentStep(-1);
      setStatus('failed');
      setPercent(0);
      setProgressMsg('Error');
      setRunning(false);
    }
  };

  const acceptFile = (file: File): boolean => {
    if (file.size > MAX_UPLOAD_BYTES) {
      setFileError(`"${file.name}" is ${(file.size / 1024 / 1024).toFixed(0)} MB — the maximum is ${MAX_UPLOAD_MB} MB.`);
      setUploadedFileName('');
      return false;
    }
    setFileError('');
    setUploadedFileName(file.name);
    return true;
  };

  const handleDrop = (e: React.DragEvent) => {
    e.preventDefault();
    const file = e.dataTransfer.files[0];
    if (file && fileRef.current) {
      const dt = new DataTransfer();
      dt.items.add(file);
      fileRef.current.files = dt.files;
      acceptFile(file);
    }
  };

  const stepState = (i: number) => {
    if (currentStep < 0) return 'idle';
    if (i < currentStep) return 'done';
    if (i === currentStep) return 'active';
    return 'idle';
  };

  return (
    <>
      <div className="page-header">
        <div>
          <h2><span className="material-icons-outlined">play_circle</span> Pipeline</h2>
          <div className="breadcrumb">Home / Pipeline Execution</div>
        </div>
      </div>

      <div className="pipeline-bar">
        <div className="pipeline-bar-label">Pipeline Status</div>
        <div className="pipeline-flow">
          {STEPS.map((step, i) => (
            <div key={step.key} style={{ display: 'contents' }}>
              <div className={`pipeline-step ${stepState(i)}`}>
                <span className="material-icons-outlined" style={{ fontSize: 16 }}>{step.icon}</span>
                <span>{step.label}</span>
              </div>
              {i < STEPS.length - 1 && (
                <span className="material-icons-outlined pipeline-arrow">chevron_right</span>
              )}
            </div>
          ))}
        </div>
      </div>

      <div className="grid-1-1">
        <div>
          <div className="card">
            <div className="card-title">
              <div className="ci ci-purple"><span className="material-icons-outlined">inventory_2</span></div>
              <h3>Deck Configuration</h3>
              <span className="tag">WBS 4.1</span>
            </div>
            <label>Deck Name</label>
            <input type="text" placeholder="e.g. D365 CE CRM Presentation" value={name} onChange={e => setName(e.target.value)} />

            <label>PPTX Source</label>
            <div className="src-toggle">
              <button className={sourceMode === 'upload' ? 'active' : ''} onClick={() => setSourceMode('upload')}>
                <span className="material-icons-outlined" style={{ fontSize: 16 }}>upload_file</span> Upload
              </button>
              <button className={sourceMode === 'path' ? 'active' : ''} onClick={() => setSourceMode('path')}>
                <span className="material-icons-outlined" style={{ fontSize: 16 }}>link</span> File Path
              </button>
            </div>

            {sourceMode === 'upload' ? (
              <>
                <div
                  className="upload-zone"
                  onClick={() => fileRef.current?.click()}
                  onDrop={handleDrop}
                  onDragOver={e => e.preventDefault()}
                >
                  <div className="u-icon"><span className="material-icons-outlined" style={{ fontSize: 24 }}>cloud_upload</span></div>
                  <div className="u-title">Drop your PPTX file here</div>
                  <div className="u-hint">or click to browse · Max 400 MB</div>
                  <input type="file" ref={fileRef} accept=".pptx" style={{ display: 'none' }} onChange={e => {
                    if (e.target.files?.[0]) acceptFile(e.target.files[0]);
                  }} />
                </div>
                {uploadedFileName && (
                  <div className="uploaded-badge" style={{ marginBottom: 16 }}>
                    <span className="material-icons-outlined" style={{ fontSize: 16 }}>check_circle</span> {uploadedFileName}
                  </div>
                )}
                {fileError && (
                  <div style={{ marginBottom: 16, color: 'var(--danger)', fontSize: 13, display: 'flex', alignItems: 'center', gap: 6 }}>
                    <span className="material-icons-outlined" style={{ fontSize: 16 }}>error_outline</span> {fileError}
                  </div>
                )}
              </>
            ) : (
              <>
                <label>PPTX File Path</label>
                <input type="text" placeholder="e.g. C:\Demos\presentation.pptx" value={pptxPath} onChange={e => setPptxPath(e.target.value)} />
              </>
            )}

            <label>Slides</label>
            {slides.map((slide, i) => (
              <div key={i} className="slide-entry">
                <div className="slide-num">Slide {i + 1}</div>
                <button className="remove-slide" onClick={() => removeSlide(i)}>
                  <span className="material-icons-outlined">close</span>
                </button>
                <div style={{ paddingTop: 8 }}>
                  <label>Title</label>
                  <input type="text" placeholder="Slide title" value={slide.title ?? ''} onChange={e => updateSlide(i, 'title', e.target.value)} />
                  <label>Script</label>
                  <textarea placeholder="Narration script..." value={slide.script ?? ''} onChange={e => updateSlide(i, 'script', e.target.value)} />
                </div>
              </div>
            ))}
            <button className="btn btn-outline" onClick={addSlide} style={{ width: '100%', justifyContent: 'center', borderStyle: 'dashed' }}>
              <span className="material-icons-outlined" style={{ fontSize: 16 }}>add</span> Add Slide
            </button>
          </div>
        </div>
        <div>
          <div className="card">
            <div className="card-title">
              <div className="ci ci-green"><span className="material-icons-outlined">play_circle</span></div>
              <h3>Pipeline Execution</h3>
            </div>
            <p className="section-desc">Runs the full orchestration: Script extraction, SSML generation, Neural TTS, Timing sync, Slide export, Video rendering.</p>
            <div className="btn-group">
              <button className="btn btn-primary" onClick={handleRun} disabled={running}>
                <span className="material-icons-outlined" style={{ fontSize: 16 }}>{running ? 'hourglass_top' : 'play_arrow'}</span>
                {running ? 'Running...' : 'Run Pipeline'}
              </button>
            </div>
            <div className="status-row">
              <span className="status-label">Status</span>
              <span className={`badge badge-${status === 'ready' ? 'pending' : status === 'processing' ? 'processing' : status === 'completed' ? 'completed' : 'failed'}`}>
                {status === 'ready' ? 'Ready' : status === 'processing' ? 'Processing...' : status === 'completed' ? 'Completed' : 'Failed'}
              </span>
            </div>
          </div>
          <div className="card">
            <div className="card-title">
              <div className="ci ci-orange"><span className="material-icons-outlined">terminal</span></div>
              <h3>Pipeline Output</h3>
            </div>
            {(running || status === 'completed') && (
              <div className="progress-section" style={{ marginBottom: 16 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 6, fontSize: 12, color: 'var(--text-secondary)' }}>
                  <span>{progressMsg}</span>
                  <span style={{ fontWeight: 600, color: status === 'completed' ? '#34a853' : 'var(--text-secondary)' }}>{percent}%</span>
                </div>
                <div className="progress-bar-track">
                  <div className="progress-bar-fill" style={{ width: `${percent}%` }}></div>
                </div>
              </div>
            )}
            <div className="result-box">{output}</div>
          </div>
        </div>
      </div>

      {/* Video Player - Full Width */}
      {videoUrl && status === 'completed' && (
        <div className="card" ref={videoRef} style={{ marginTop: 24 }}>
          <div className="card-title">
            <div className="ci ci-green"><span className="material-icons-outlined">movie</span></div>
            <h3>Generated Video</h3>
            <span className="badge badge-completed">Ready</span>
          </div>
          <video
            controls
            preload="metadata"
            onLoadedMetadata={e => { e.currentTarget.muted = false; e.currentTarget.volume = 1; }}
            style={{ width: '100%', borderRadius: 8, background: '#000', maxHeight: 500 }}
            src={videoUrl}
          >
            Your browser does not support the video tag.
          </video>
          <div style={{ marginTop: 12, display: 'flex', gap: 8 }}>
            <a href={videoUrl} download className="btn btn-primary" style={{ textDecoration: 'none' }}>
              <span className="material-icons-outlined" style={{ fontSize: 16 }}>download</span> Download MP4
            </a>
            {result?.subtitlePath && (
              <a href={getMediaUrl(result.subtitlePath)} download className="btn btn-outline" style={{ textDecoration: 'none' }}>
                <span className="material-icons-outlined" style={{ fontSize: 16 }}>subtitles</span> Download SRT
              </a>
            )}
          </div>
        </div>
      )

      }

      {/* Processing Overlay */}
      {running && (
        <div className="processing-overlay active">
          <div className="proc-card">
            <div className="proc-spin"></div>
            <div className="proc-title">Processing Pipeline</div>
            <div className="proc-sub">Generating narrated video from your presentation</div>
            <div className="proc-percent" style={{ fontSize: 32, fontWeight: 700, color: 'var(--primary)', margin: '12px 0 4px' }}>
              {percent}%
            </div>
            <div className="progress-bar-track" style={{ width: '80%', margin: '0 auto 16px' }}>
              <div className="progress-bar-fill" style={{ width: `${percent}%` }}></div>
            </div>
            <div className="proc-step">
              <span className="material-icons-outlined" style={{ fontSize: 16 }}>sync</span>
              {progressMsg || STEPS[currentStep]?.label || 'Initializing'}
            </div>
          </div>
        </div>
      )}
    </>
  );
}

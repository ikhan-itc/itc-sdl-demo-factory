import { useState, useRef } from 'react';
import { runPipeline, uploadFile, type PipelineResult, type SlideData } from '../api';

const STEPS = ['Upload PPTX', 'Extract Script', 'Generate Speech', 'Render Video'];

interface LogEntry {
  text: string;
  type: 'info' | 'success' | 'error';
}

export default function Pipeline() {
  const [name, setName] = useState('');
  const [sourceMode, setSourceMode] = useState<'upload' | 'path'>('upload');
  const [pptxPath, setPptxPath] = useState('');
  const [slides, setSlides] = useState<SlideData[]>([]);
  const [running, setRunning] = useState(false);
  const [currentStep, setCurrentStep] = useState(-1);
  const [result, setResult] = useState<PipelineResult | null>(null);
  const [logs, setLogs] = useState<LogEntry[]>([]);
  const fileRef = useRef<HTMLInputElement>(null);

  const log = (text: string, type: LogEntry['type'] = 'info') =>
    setLogs(prev => [...prev, { text: `[${new Date().toLocaleTimeString()}] ${text}`, type }]);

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

  const handleRun = async () => {
    setRunning(true);
    setResult(null);
    setLogs([]);
    setCurrentStep(0);

    try {
      let path = pptxPath;

      // Upload file if needed
      if (sourceMode === 'upload' && fileRef.current?.files?.[0]) {
        log('Uploading PPTX file...');
        const upload = await uploadFile(fileRef.current.files[0]);
        path = upload.path;
        log(`Uploaded: ${upload.fileName} (${(upload.size / 1024).toFixed(0)} KB)`, 'success');
      }

      if (!path) {
        log('No PPTX path specified', 'error');
        setRunning(false);
        return;
      }

      setCurrentStep(1);
      log('Starting pipeline...');

      const res = await runPipeline({
        name: name || 'Demo',
        pptxPath: path,
        slides: slides.filter(s => s.title || s.script),
      });

      setResult(res);
      setCurrentStep(res.success ? 3 : -1);
      log(res.message, res.success ? 'success' : 'error');

      if (res.errors?.length) {
        res.errors.forEach(e => log(e, 'error'));
      }
    } catch (err) {
      log(`Error: ${err instanceof Error ? err.message : err}`, 'error');
      setCurrentStep(-1);
    } finally {
      setRunning(false);
    }
  };

  return (
    <>
      <div className="page-header">
        <h2>Pipeline</h2>
        <p>Run the PPTX-to-Video pipeline</p>
      </div>

      <div className="pipeline-steps">
        {STEPS.map((step, i) => (
          <div key={step} className={`pipeline-step ${i < currentStep ? 'done' : i === currentStep ? 'active' : ''}`}>
            <span className="material-icons-outlined" style={{ fontSize: 16, display: 'block', marginBottom: 4 }}>
              {i < currentStep ? 'check_circle' : i === currentStep ? 'pending' : 'radio_button_unchecked'}
            </span>
            {step}
          </div>
        ))}
      </div>

      <div className="card" style={{ marginBottom: 24 }}>
        <div className="form-group">
          <label>Deck Name</label>
          <input className="form-input" placeholder="My Demo Deck" value={name} onChange={e => setName(e.target.value)} />
        </div>

        <div className="toggle-group">
          <button className={`toggle-btn ${sourceMode === 'upload' ? 'active' : ''}`} onClick={() => setSourceMode('upload')}>
            Upload File
          </button>
          <button className={`toggle-btn ${sourceMode === 'path' ? 'active' : ''}`} onClick={() => setSourceMode('path')}>
            File Path
          </button>
        </div>

        {sourceMode === 'upload' ? (
          <div className="form-group">
            <label>PPTX File</label>
            <input type="file" accept=".pptx" ref={fileRef} className="form-input" />
          </div>
        ) : (
          <div className="form-group">
            <label>PPTX Path</label>
            <input className="form-input" placeholder="C:\path\to\presentation.pptx" value={pptxPath} onChange={e => setPptxPath(e.target.value)} />
          </div>
        )}

        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
          <h3 style={{ fontSize: 16, fontWeight: 700 }}>Slides (optional)</h3>
          <button className="btn btn-outline" onClick={addSlide} style={{ padding: '6px 14px', fontSize: 13 }}>
            <span className="material-icons-outlined" style={{ fontSize: 16 }}>add</span> Add Slide
          </button>
        </div>

        {slides.map((slide, i) => (
          <div key={i} className="slide-entry">
            <div className="slide-entry-header">
              <h4>Slide {i + 1}</h4>
              <button className="btn-remove" onClick={() => removeSlide(i)}>
                <span className="material-icons-outlined" style={{ fontSize: 18 }}>close</span>
              </button>
            </div>
            <div className="form-group">
              <label>Title</label>
              <input className="form-input" placeholder="Slide title" value={slide.title ?? ''} onChange={e => updateSlide(i, 'title', e.target.value)} />
            </div>
            <div className="form-group">
              <label>Script / Speaker Notes</label>
              <textarea className="form-input" placeholder="Narration script..." value={slide.script ?? ''} onChange={e => updateSlide(i, 'script', e.target.value)} />
            </div>
          </div>
        ))}

        <button className="btn btn-primary" onClick={handleRun} disabled={running} style={{ marginTop: 8 }}>
          <span className="material-icons-outlined">{running ? 'hourglass_top' : 'play_circle'}</span>
          {running ? 'Running...' : 'Run Pipeline'}
        </button>
      </div>

      {logs.length > 0 && (
        <div className="card" style={{ marginBottom: 24 }}>
          <h3 style={{ marginBottom: 12, fontSize: 16, fontWeight: 700 }}>Output Console</h3>
          <div className="console">
            {logs.map((l, i) => (
              <div key={i} className={l.type}>{l.text}</div>
            ))}
          </div>
        </div>
      )}

      {result?.success && result.outputPath && (
        <div className="card">
          <h3 style={{ marginBottom: 12, fontSize: 16, fontWeight: 700 }}>Result</h3>
          <p style={{ marginBottom: 12 }}>{result.message}</p>
          <div style={{ display: 'flex', gap: 8 }}>
            <span className="badge badge-success">Video: {result.outputPath}</span>
            {result.subtitlePath && <span className="badge badge-info">Subtitles: {result.subtitlePath}</span>}
          </div>
        </div>
      )}
    </>
  );
}

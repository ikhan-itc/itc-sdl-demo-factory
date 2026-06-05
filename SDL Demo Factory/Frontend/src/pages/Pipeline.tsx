import { useState, useRef } from 'react';
import { runPipeline, uploadFile, type PipelineResult, type SlideData } from '../api';

const STEPS = [
  { key: 'script', icon: 'description', label: 'Script' },
  { key: 'ssml', icon: 'code', label: 'SSML' },
  { key: 'tts', icon: 'record_voice_over', label: 'TTS' },
  { key: 'timing', icon: 'timer', label: 'Timing' },
  { key: 'ppt', icon: 'slideshow', label: 'PPT' },
  { key: 'video', icon: 'movie', label: 'Video' },
];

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
    setRunning(true);
    setResult(null);
    setOutput('');
    setCurrentStep(0);
    setStatus('processing');

    try {
      let path = pptxPath;

      if (sourceMode === 'upload' && fileRef.current?.files?.[0]) {
        log(`[${new Date().toLocaleTimeString()}] Uploading PPTX file...`);
        const upload = await uploadFile(fileRef.current.files[0]);
        path = upload.path;
        setUploadedFileName(upload.fileName);
        log(`[${new Date().toLocaleTimeString()}] Uploaded: ${upload.fileName} (${(upload.size / 1024).toFixed(0)} KB)`);
      }

      if (!path) {
        log(`[${new Date().toLocaleTimeString()}] ❌ No PPTX path specified`);
        setRunning(false);
        setStatus('failed');
        return;
      }

      setCurrentStep(1);
      log(`[${new Date().toLocaleTimeString()}] Starting pipeline...`);

      const res = await runPipeline({
        name: name || 'Demo',
        pptxPath: path,
        slides: slides.filter(s => s.title || s.script),
      });

      setResult(res);
      setCurrentStep(res.success ? 5 : -1);
      setStatus(res.success ? 'completed' : 'failed');
      log(`[${new Date().toLocaleTimeString()}] ${res.success ? '✅' : '❌'} ${res.message}`);

      if (res.errors?.length) {
        res.errors.forEach(e => log(`[${new Date().toLocaleTimeString()}] ❌ ${e}`));
      }
      if (res.success && res.outputPath) {
        log(`\nOutput: ${res.outputPath}`);
        if (res.subtitlePath) log(`Subtitles: ${res.subtitlePath}`);
      }
    } catch (err) {
      log(`[${new Date().toLocaleTimeString()}] ❌ Error: ${err instanceof Error ? err.message : err}`);
      setCurrentStep(-1);
      setStatus('failed');
    } finally {
      setRunning(false);
    }
  };

  const handleDrop = (e: React.DragEvent) => {
    e.preventDefault();
    if (e.dataTransfer.files[0] && fileRef.current) {
      const dt = new DataTransfer();
      dt.items.add(e.dataTransfer.files[0]);
      fileRef.current.files = dt.files;
      setUploadedFileName(e.dataTransfer.files[0].name);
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
                  <div className="u-hint">or click to browse · Max 50 MB</div>
                  <input type="file" ref={fileRef} accept=".pptx" style={{ display: 'none' }} onChange={e => {
                    if (e.target.files?.[0]) setUploadedFileName(e.target.files[0].name);
                  }} />
                </div>
                {uploadedFileName && (
                  <div className="uploaded-badge" style={{ marginBottom: 16 }}>
                    <span className="material-icons-outlined" style={{ fontSize: 16 }}>check_circle</span> {uploadedFileName}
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
            <div className="result-box">{output}</div>
          </div>
        </div>
      </div>

      {/* Processing Overlay */}
      {running && (
        <div className="processing-overlay active">
          <div className="proc-card">
            <div className="proc-spin"></div>
            <div className="proc-title">Processing Pipeline</div>
            <div className="proc-sub">Generating narrated video from your presentation</div>
            <div className="proc-step">
              <span className="material-icons-outlined" style={{ fontSize: 16 }}>sync</span>
              {STEPS[currentStep]?.label ?? 'Initializing'}...
            </div>
          </div>
        </div>
      )}
    </>
  );
}

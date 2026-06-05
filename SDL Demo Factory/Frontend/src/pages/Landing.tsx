import { Link } from 'react-router-dom';

const features = [
  { icon: 'slideshow', title: 'PPTX Extraction', desc: 'Extract scripts, titles, and bullet points from PowerPoint presentations automatically.' },
  { icon: 'record_voice_over', title: 'Neural TTS', desc: 'Generate natural human-like narration using Microsoft Edge neural text-to-speech.' },
  { icon: 'smart_display', title: 'Video Export', desc: 'Render narrated MP4 videos with slide visuals, subtitles, and normalized audio.' },
  { icon: 'subtitles', title: 'SRT Subtitles', desc: 'Auto-generated subtitle files synchronized with narration timings.' },
  { icon: 'tune', title: 'Audio Processing', desc: 'FFmpeg-powered audio normalization, format conversion, and loudness targeting.' },
  { icon: 'bolt', title: 'One-Click Pipeline', desc: 'Upload a PPTX and get a fully narrated, subtitled video in one click.' },
];

const steps = [
  { num: '01', label: 'Upload PPTX' },
  { num: '02', label: 'Extract Script' },
  { num: '03', label: 'Generate SSML' },
  { num: '04', label: 'Synthesize Speech' },
  { num: '05', label: 'Render Video' },
  { num: '06', label: 'Export MP4' },
];

export default function Landing() {
  return (
    <div className="landing">
      <nav className="landing-nav">
        <Link to="/" className="landing-nav-brand">
          <span className="material-icons-outlined" style={{ color: '#0078D4', fontSize: 28 }}>auto_fix_high</span>
          SDL Demo Factory
        </Link>
        <Link to="/dashboard" className="btn btn-primary">
          <span className="material-icons-outlined">arrow_forward</span>
          Open Dashboard
        </Link>
      </nav>

      <section className="landing-hero">
        <h1>Transform Presentations into Narrated Videos</h1>
        <p>Upload a PowerPoint, and Demo Factory automatically generates narrated MP4 videos with neural TTS, synchronized subtitles, and professional audio.</p>
        <Link to="/pipeline" className="btn btn-primary" style={{ padding: '14px 32px', fontSize: 16 }}>
          <span className="material-icons-outlined">play_circle</span>
          Start Pipeline
        </Link>
      </section>

      <section className="landing-features">
        {features.map(f => (
          <div key={f.title} className="landing-feature">
            <div className="icon">
              <span className="material-icons-outlined">{f.icon}</span>
            </div>
            <h3>{f.title}</h3>
            <p>{f.desc}</p>
          </div>
        ))}
      </section>

      <section className="landing-pipeline">
        <h2>End-to-End Pipeline</h2>
        <div className="pipeline-flow">
          {steps.map((s, i) => (
            <div key={s.num} style={{ display: 'flex', alignItems: 'center', gap: 16 }}>
              <div className="pipeline-flow-step">
                <div className="number">Step {s.num}</div>
                <div className="label">{s.label}</div>
              </div>
              {i < steps.length - 1 && <span className="pipeline-flow-arrow">→</span>}
            </div>
          ))}
        </div>
      </section>

      <section className="landing-stats">
        {[
          { value: '6-Step', label: 'Automated Pipeline' },
          { value: 'Neural', label: 'TTS Voices' },
          { value: '1080p', label: 'Video Output' },
          { value: '.NET 10', label: 'Function App' },
        ].map(s => (
          <div key={s.label} className="landing-stat">
            <div className="value">{s.value}</div>
            <div className="label">{s.label}</div>
          </div>
        ))}
      </section>

      <section className="landing-cta">
        <h2>Ready to Create?</h2>
        <p>Upload your PowerPoint and generate a narrated video in minutes.</p>
        <Link to="/pipeline" className="btn btn-primary" style={{ padding: '14px 32px', fontSize: 16 }}>
          Get Started
        </Link>
      </section>

      <footer className="landing-footer">
        &copy; {new Date().getFullYear()} ITC Worldwide &mdash; SDL Demo Factory Pipeline
      </footer>
    </div>
  );
}

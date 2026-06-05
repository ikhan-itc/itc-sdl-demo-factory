import { Link } from 'react-router-dom';

const features = [
  { icon: 'auto_stories', title: 'Smart Script Extraction', desc: 'Automatically parses slide content, speaker notes, and bullet points using OpenXML. Generates natural presenter narration when scripts aren\'t provided.' },
  { icon: 'record_voice_over', title: 'Neural Voice Synthesis', desc: 'Microsoft Edge TTS with AriaNeural voice — natural prosody, presenter-quality delivery with SSML markup for precise control over pacing and emphasis.' },
  { icon: 'subtitles', title: 'Burned-In Subtitles', desc: 'Automatically generates SRT subtitle files and burns them directly into the video output. Perfect for accessibility and silent playback scenarios.' },
  { icon: 'hd', title: 'Full HD Output', desc: 'Every video renders at 1920×1080 with H.264 encoding, AAC audio at 192kbps, and loudness normalization at -14 LUFS for broadcast-ready quality.' },
  { icon: 'slideshow', title: 'Pixel-Perfect Slides', desc: 'PowerPoint COM automation exports each slide at native resolution, preserving animations, fonts, charts, and complex layouts exactly as designed.' },
  { icon: 'speed', title: 'Real-Time Pipeline', desc: 'Live status tracking with step-by-step progress indicators, activity timeline, and detailed logging. Full visibility into every stage of processing.' },
];

const pipelineSteps = [
  { num: 1, icon: 'upload_file', label: 'Upload', desc: 'Drop your PPTX file' },
  { num: 2, icon: 'description', label: 'Script', desc: 'Extract narration text' },
  { num: 3, icon: 'code', label: 'SSML', desc: 'Generate speech markup' },
  { num: 4, icon: 'record_voice_over', label: 'TTS', desc: 'Neural voice synthesis' },
  { num: 5, icon: 'timer', label: 'Timing', desc: 'Sync slides to audio' },
  { num: 6, icon: 'movie', label: 'Video', desc: 'Render final MP4' },
];

const stats = [
  { value: '1080p', label: 'Video Resolution' },
  { value: '6', label: 'Pipeline Stages' },
  { value: '100%', label: 'Automated' },
  { value: '<2min', label: 'Per Slide Average' },
];

const techStack = [
  { icon: '.NET', label: '.NET 10', desc: 'Azure Functions Isolated Worker backend', bgColor: '#e8f0fe' },
  { icon: 'record_voice_over', label: 'Edge TTS', desc: 'Microsoft neural TTS with AriaNeural voice', bgColor: '#d2e3fc', isMaterial: true },
  { icon: 'videocam', label: 'FFmpeg', desc: 'H.264 encoding, audio normalization, subtitle burning', bgColor: '#e8f0fe', isMaterial: true },
  { icon: 'slideshow', label: 'OpenXML + COM', desc: 'DocumentFormat.OpenXML + PowerPoint COM automation', bgColor: '#d2e3fc', isMaterial: true },
];

const heroCards = [
  { cls: 'hcf-1', icon: 'description', bg: '#e8f0fe', color: '#1a73e8', title: 'Script Extraction', sub: 'OpenXML parsing' },
  { cls: 'hcf-2', icon: 'record_voice_over', bg: '#e8f0fe', color: '#1557b0', title: 'Neural TTS', sub: 'Edge TTS · AriaNeural' },
  { cls: 'hcf-3', icon: 'timer', bg: '#d2e3fc', color: '#1a73e8', title: 'Timing Sync', sub: 'Frame-accurate cues' },
  { cls: 'hcf-4', icon: 'slideshow', bg: '#e8f0fe', color: '#1765cc', title: 'Slide Export', sub: '1920×1080 PNG' },
  { cls: 'hcf-5', icon: 'movie', bg: '#d2e3fc', color: '#1557b0', title: 'Video Render', sub: 'H.264 + AAC + SRT' },
];

export default function Landing() {
  return (
    <div className="landing-page">
      {/* Animated background */}
      <div className="landing-bg">
        <div className="orb orb-1"></div>
        <div className="orb orb-2"></div>
        <div className="orb orb-3"></div>
        <div className="orb orb-4"></div>
      </div>
      <div className="grid-overlay"></div>

      {/* Landing Nav */}
      <nav className="landing-nav">
        <Link to="/" className="landing-nav-brand">
          <img src="/images/itc-logo-full.png" alt="ITC Worldwide" style={{ height: 28 }} />
          <span className="brand-pipe">|</span>
          <span className="brand-product">Demo Factory</span>
        </Link>
        <div className="landing-nav-links">
          <a href="#pipeline-section">Pipeline</a>
          <a href="#features-section">Features</a>
          <a href="#tech-section">Technology</a>
          <Link to="/dashboard" className="nav-cta">Open Dashboard</Link>
        </div>
      </nav>

      {/* Hero */}
      <section className="landing-section hero">
        <div className="hero-content">
          <div className="hero-eyebrow">
            <span className="pulse-dot"></span>
            ITC Worldwide · Automated Video Pipeline
          </div>
          <h1>
            Turn slides into<br/>
            <span className="gradient-text">narrated videos</span><br/>
            automatically.
          </h1>
          <p className="hero-sub">
            Demo Factory transforms your PowerPoint presentations into fully narrated,
            subtitle-ready MP4 videos — powered by neural TTS, intelligent scripting,
            and frame-perfect timing.
          </p>
          <div className="hero-actions">
            <Link to="/dashboard" className="hero-btn-primary">
              <span className="material-icons-outlined">rocket_launch</span>
              Get Started
            </Link>
            <a href="#pipeline-section" className="hero-btn-secondary">
              <span className="material-icons-outlined">play_circle</span>
              See How It Works
            </a>
          </div>
        </div>
        <div className="hero-visual">
          <div className="hero-pipeline-visual">
            {heroCards.map(c => (
              <div key={c.cls} className={`hero-card-float ${c.cls}`}>
                <div className="hcf-icon" style={{ background: c.bg }}>
                  <span className="material-icons-outlined" style={{ color: c.color }}>{c.icon}</span>
                </div>
                <div className="hcf-title">{c.title}</div>
                <div className="hcf-sub">{c.sub}</div>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* Pipeline Flow Section */}
      <section className="section-pipeline" id="pipeline-section">
        <div className="section-header">
          <div className="overline"><span className="sh-line"></span> HOW IT WORKS <span className="sh-line"></span></div>
          <h2>Six-stage intelligent pipeline</h2>
          <p>From raw PPTX to production-ready narrated video — every step fully automated with intelligent defaults.</p>
        </div>
        <div className="pipeline-flow-visual">
          {pipelineSteps.map((step, i) => (
            <div key={step.num} style={{ display: 'contents' }}>
              <div className="pf-step">
                <div className="pf-step-icon">
                  <span className="material-icons-outlined">{step.icon}</span>
                  <span className="pf-step-num">{step.num}</span>
                </div>
                <span className="pf-step-label">{step.label}</span>
                <span className="pf-step-desc">{step.desc}</span>
              </div>
              {i < pipelineSteps.length - 1 && (
                <span className="material-icons-outlined pf-arrow">trending_flat</span>
              )}
            </div>
          ))}
        </div>
      </section>

      {/* Features Section */}
      <section className="section-features" id="features-section">
        <div className="section-header">
          <div className="overline"><span className="sh-line"></span> CAPABILITIES <span className="sh-line"></span></div>
          <h2>Everything you need for<br/>automated video production</h2>
          <p>Built specifically for demo creation, training content, and presentation-to-video workflows.</p>
        </div>
        <div className="features-grid">
          {features.map(f => (
            <div key={f.title} className="feature-card">
              <div className="feature-icon">
                <span className="material-icons-outlined">{f.icon}</span>
              </div>
              <h3>{f.title}</h3>
              <p>{f.desc}</p>
            </div>
          ))}
        </div>
      </section>

      {/* Stats Section */}
      <section className="section-stats">
        <div className="stats-bar">
          {stats.map(s => (
            <div key={s.label} className="stat-item">
              <div className="stat-value-landing">{s.value}</div>
              <div className="stat-label-landing">{s.label}</div>
            </div>
          ))}
        </div>
      </section>

      {/* Tech Stack */}
      <section className="section-tech" id="tech-section">
        <div className="section-header">
          <div className="overline"><span className="sh-line"></span> POWERED BY <span className="sh-line"></span></div>
          <h2>Enterprise-grade technology stack</h2>
          <p>Built on Microsoft's ecosystem with industry-standard media tools.</p>
        </div>
        <div className="tech-grid">
          {techStack.map(t => (
            <div key={t.label} className="tech-card">
              <div className="tech-card-icon" style={{ background: t.bgColor }}>
                {t.isMaterial
                  ? <span className="material-icons-outlined" style={{ color: '#1a73e8', fontSize: 28 }}>{t.icon}</span>
                  : <span style={{ color: '#1a73e8' }}>{t.icon}</span>
                }
              </div>
              <h4>{t.label}</h4>
              <p>{t.desc}</p>
            </div>
          ))}
        </div>
      </section>

      {/* CTA Section */}
      <section className="section-cta">
        <div className="cta-box">
          <h2>Ready to automate your<br/>video production?</h2>
          <p>Upload a PowerPoint, click run, and get a narrated video — it's that simple.</p>
          <Link to="/dashboard" className="hero-btn-primary" style={{ position: 'relative' }}>
            <span className="material-icons-outlined">rocket_launch</span>
            Launch Dashboard
          </Link>
        </div>
      </section>

      {/* Footer */}
      <div className="landing-footer">        <div className="landing-footer-brand">
          <img src="/images/itc-logo.png" alt="ITC" style={{ height: 20, opacity: 0.6 }} />
          <span>ITC Worldwide</span>
        </div>        <p>Advisory · Business Consulting · Managed Services · Demo Factory v2.0</p>
      </div>
    </div>
  );
}

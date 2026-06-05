import { Link } from 'react-router-dom';

export default function Dashboard() {
  return (
    <>
      <div className="page-header">
        <div>
          <h2><span className="material-icons-outlined">dashboard</span> Dashboard</h2>
          <div className="breadcrumb">Home / Overview</div>
        </div>
        <div className="btn-group">
          <Link to="/pipeline" className="btn btn-primary">
            <span className="material-icons-outlined" style={{ fontSize: 16 }}>play_arrow</span> New Pipeline Run
          </Link>
        </div>
      </div>

      <div className="kpi-grid">
        <div className="kpi-card">
          <div className="kpi-top">
            <span className="kpi-label">Total Runs</span>
            <div className="kpi-icon-wrap ci-blue"><span className="material-icons-outlined">rocket_launch</span></div>
          </div>
          <div className="kpi-value">0</div>
          <div className="kpi-change neutral">No runs yet</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-top">
            <span className="kpi-label">Success Rate</span>
            <div className="kpi-icon-wrap ci-green"><span className="material-icons-outlined">check_circle</span></div>
          </div>
          <div className="kpi-value">&mdash;</div>
          <div className="kpi-change neutral">Awaiting data</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-top">
            <span className="kpi-label">Avg Duration</span>
            <div className="kpi-icon-wrap ci-orange"><span className="material-icons-outlined">timer</span></div>
          </div>
          <div className="kpi-value">&mdash;</div>
          <div className="kpi-change neutral">No data</div>
        </div>
        <div className="kpi-card">
          <div className="kpi-top">
            <span className="kpi-label">Videos Generated</span>
            <div className="kpi-icon-wrap ci-purple"><span className="material-icons-outlined">movie</span></div>
          </div>
          <div className="kpi-value">0</div>
          <div className="kpi-change neutral">No videos yet</div>
        </div>
      </div>

      <div className="grid-2-1">
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-title">
            <div className="ci ci-blue"><span className="material-icons-outlined">list_alt</span></div>
            <h3>Recent Pipeline Runs</h3>
          </div>
          <table className="data-table">
            <thead><tr><th>Deck Name</th><th>Slides</th><th>Duration</th><th>Status</th><th>Time</th></tr></thead>
            <tbody>
              <tr><td colSpan={5} style={{ textAlign: 'center', color: 'var(--text-muted)', padding: 32 }}>
                No pipeline runs yet. Click <strong>New Pipeline Run</strong> to get started.
              </td></tr>
            </tbody>
          </table>
        </div>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          <div className="card" style={{ marginBottom: 0 }}>
            <div className="card-title">
              <div className="ci ci-green"><span className="material-icons-outlined">monitor_heart</span></div>
              <h3>System Health</h3>
            </div>
            <div className="health-row">
              <span className="hl"><span className="health-dot ok"></span> API Server</span>
              <span className="health-tag ok">Online</span>
            </div>
            <div className="health-row">
              <span className="hl"><span className="health-dot ok"></span> Edge TTS</span>
              <span className="health-tag ok">Available</span>
            </div>
            <div className="health-row">
              <span className="hl"><span className="health-dot ok"></span> FFmpeg</span>
              <span className="health-tag ok">Available</span>
            </div>
            <div className="health-row">
              <span className="hl"><span className="health-dot ok"></span> PowerPoint</span>
              <span className="health-tag ok">Available</span>
            </div>
          </div>
          <div className="card" style={{ marginBottom: 0 }}>
            <div className="card-title">
              <div className="ci ci-orange"><span className="material-icons-outlined">bolt</span></div>
              <h3>Quick Actions</h3>
            </div>
            <div className="qa-grid">
              <Link to="/pipeline" className="qa-item">
                <span className="material-icons-outlined">inventory_2</span><span>Run Pipeline</span>
              </Link>
              <Link to="/slides" className="qa-item">
                <span className="material-icons-outlined">auto_stories</span><span>Extract Script</span>
              </Link>
              <Link to="/ssml" className="qa-item">
                <span className="material-icons-outlined">code</span><span>Generate SSML</span>
              </Link>
              <Link to="/settings" className="qa-item">
                <span className="material-icons-outlined">settings</span><span>Settings</span>
              </Link>
            </div>
          </div>
        </div>
      </div>

      <div className="grid-1-1">
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-title">
            <div className="ci ci-purple"><span className="material-icons-outlined">schedule</span></div>
            <h3>Activity Timeline</h3>
          </div>
          <div className="timeline">
            <div className="tl-item">
              <div className="tl-dot blue"></div>
              <div className="tl-time">Just now</div>
              <div className="tl-text"><strong>Dashboard initialized</strong> — System is ready for pipeline runs.</div>
            </div>
          </div>
        </div>
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-title">
            <div className="ci ci-blue"><span className="material-icons-outlined">lightbulb</span></div>
            <h3>Pipeline Insights</h3>
          </div>
          <div className="insight-card">
            <div className="insight-title">
              <span className="material-icons-outlined" style={{ fontSize: 18, color: 'var(--primary)' }}>record_voice_over</span> TTS Engine
            </div>
            <div className="insight-desc">Using <strong>Edge TTS</strong> (en-US-AriaNeural) — Microsoft neural voice with natural prosody.</div>
          </div>
          <div className="insight-card">
            <div className="insight-title">
              <span className="material-icons-outlined" style={{ fontSize: 18, color: 'var(--success)' }}>videocam</span> Video Encoding
            </div>
            <div className="insight-desc">FFmpeg H.264 at 1920×1080, AAC 192kbps stereo, loudnorm -14 LUFS with burned subtitles.</div>
          </div>
          <div className="insight-card">
            <div className="insight-title">
              <span className="material-icons-outlined" style={{ fontSize: 18, color: 'var(--warning)' }}>slideshow</span> Slide Export
            </div>
            <div className="insight-desc">PowerPoint COM automation exports each slide as 1920×1080 PNG for pixel-perfect rendering.</div>
          </div>
          <div className="insight-card">
            <div className="insight-title">
              <span className="material-icons-outlined" style={{ fontSize: 18, color: '#7c3aed' }}>speaker_notes</span> Narration
            </div>
            <div className="insight-desc">Auto-generates natural presenter narration from slide content. Speaker notes used when available.</div>
          </div>
        </div>
      </div>

      <div className="main-footer">
        <div className="footer-brand">
          <img src="/images/itc-logo.png" alt="ITC" style={{ height: 16 }} />
          <strong style={{ color: 'var(--text-secondary)' }}>ITC Worldwide</strong>
          <span>· Advisory · Business Consulting · Managed Services</span>
        </div>
        <div>Powered by ITC Worldwide · Demo Factory v2.0 · .NET 10 · Edge TTS · FFmpeg</div>
      </div>
    </>
  );
}

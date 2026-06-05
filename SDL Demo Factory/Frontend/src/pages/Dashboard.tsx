export default function Dashboard() {
  return (
    <>
      <div className="page-header">
        <h2>Dashboard</h2>
        <p>Pipeline overview and recent activity</p>
      </div>

      <div className="card-grid">
        {[
          { icon: 'play_circle', label: 'Total Runs', value: '—', color: 'blue' },
          { icon: 'check_circle', label: 'Successful', value: '—', color: 'green' },
          { icon: 'schedule', label: 'Avg Duration', value: '—', color: 'amber' },
          { icon: 'videocam', label: 'Videos Created', value: '—', color: 'blue' },
        ].map(s => (
          <div key={s.label} className="card stat-card">
            <div className={`stat-icon ${s.color}`}>
              <span className="material-icons-outlined">{s.icon}</span>
            </div>
            <div>
              <div className="stat-value">{s.value}</div>
              <div className="stat-label">{s.label}</div>
            </div>
          </div>
        ))}
      </div>

      <div className="card" style={{ marginBottom: 24 }}>
        <h3 style={{ marginBottom: 16, fontSize: 16, fontWeight: 700 }}>Quick Actions</h3>
        <div style={{ display: 'flex', gap: 12, flexWrap: 'wrap' }}>
          <a href="/pipeline" className="btn btn-primary">
            <span className="material-icons-outlined">play_circle</span>
            Run Pipeline
          </a>
          <a href="/slides" className="btn btn-outline">
            <span className="material-icons-outlined">slideshow</span>
            Extract Script
          </a>
          <a href="/ssml" className="btn btn-outline">
            <span className="material-icons-outlined">record_voice_over</span>
            Generate SSML
          </a>
        </div>
      </div>

      <div className="card">
        <h3 style={{ marginBottom: 16, fontSize: 16, fontWeight: 700 }}>System Health</h3>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(200px, 1fr))', gap: 12 }}>
          {[
            { label: 'Function App', status: 'Online' },
            { label: 'Edge TTS', status: 'Available' },
            { label: 'FFmpeg', status: 'Available' },
            { label: 'PowerPoint COM', status: 'Available' },
          ].map(h => (
            <div key={h.label} style={{ display: 'flex', justifyContent: 'space-between', padding: '8px 0', borderBottom: '1px solid var(--border)' }}>
              <span style={{ fontWeight: 600, fontSize: 14 }}>{h.label}</span>
              <span className="badge badge-success">{h.status}</span>
            </div>
          ))}
        </div>
      </div>
    </>
  );
}

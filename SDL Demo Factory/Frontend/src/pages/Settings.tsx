export default function Settings() {
  const sections = [
    { title: 'TTS Configuration', icon: 'record_voice_over', ciClass: 'ci-blue', items: [
      { key: 'Engine', value: 'Microsoft Edge Neural TTS' },
      { key: 'Voice', value: 'en-US-AriaNeural' },
      { key: 'Fallback', value: 'Windows SAPI' },
      { key: 'Output Format', value: 'WAV 44100Hz Stereo' },
    ]},
    { title: 'Video Configuration', icon: 'videocam', ciClass: 'ci-green', items: [
      { key: 'Resolution', value: '1920×1080' },
      { key: 'Codec', value: 'H.264 (libx264)' },
      { key: 'Audio', value: 'AAC 192kbps' },
      { key: 'Loudness', value: '-16 LUFS (EBU R128)' },
    ]},
    { title: 'Paths', icon: 'folder', ciClass: 'ci-orange', items: [
      { key: 'FFmpeg', value: 'Auto-detected (WinGet)' },
      { key: 'Edge TTS', value: '%APPDATA%\\Python\\Python314\\Scripts\\edge-tts.exe' },
      { key: 'Uploads', value: '%LOCALAPPDATA%\\DemoFactory\\uploads' },
    ]},
    { title: 'Backend', icon: 'dns', ciClass: 'ci-purple', items: [
      { key: 'Runtime', value: '.NET 10 Azure Functions' },
      { key: 'Framework', value: 'Isolated Worker' },
      { key: 'Port', value: '7071' },
    ]},
  ];

  return (
    <>
      <div className="page-header">
        <div>
          <h2><span className="material-icons-outlined">settings</span> Settings</h2>
          <div className="breadcrumb">Home / System Configuration</div>
        </div>
      </div>

      {sections.map(section => (
        <div key={section.title} className="card">
          <div className="card-title">
            <div className={`ci ${section.ciClass}`}><span className="material-icons-outlined">{section.icon}</span></div>
            <h3>{section.title}</h3>
          </div>
          {section.items.map(item => (
            <div key={item.key} className="health-row">
              <span className="hl" style={{ fontWeight: 600, fontSize: 13 }}>{item.key}</span>
              <span style={{ fontSize: 13, color: 'var(--text-muted)', fontFamily: "'Cascadia Code', 'Consolas', monospace" }}>{item.value}</span>
            </div>
          ))}
        </div>
      ))}
    </>
  );
}

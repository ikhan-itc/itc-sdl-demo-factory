export default function Settings() {
  const settings = [
    { section: 'TTS Configuration', items: [
      { key: 'Engine', value: 'Microsoft Edge Neural TTS' },
      { key: 'Voice', value: 'en-US-AriaNeural' },
      { key: 'Fallback', value: 'Windows SAPI' },
      { key: 'Output Format', value: 'WAV 44100Hz Stereo' },
    ]},
    { section: 'Video Configuration', items: [
      { key: 'Resolution', value: '1920x1080' },
      { key: 'Codec', value: 'H.264 (libx264)' },
      { key: 'Audio', value: 'AAC 192kbps' },
      { key: 'Loudness', value: '-16 LUFS (EBU R128)' },
    ]},
    { section: 'Paths', items: [
      { key: 'FFmpeg', value: 'Auto-detected (WinGet)' },
      { key: 'Edge TTS', value: '%APPDATA%\\Python\\Python314\\Scripts\\edge-tts.exe' },
      { key: 'Uploads', value: '%LOCALAPPDATA%\\DemoFactory\\uploads' },
    ]},
    { section: 'Backend', items: [
      { key: 'Runtime', value: '.NET 10 Azure Functions' },
      { key: 'Framework', value: 'Isolated Worker' },
      { key: 'Port', value: '7071' },
    ]},
  ];

  return (
    <>
      <div className="page-header">
        <h2>Settings</h2>
        <p>System configuration and tool paths</p>
      </div>

      {settings.map(section => (
        <div key={section.section} className="card" style={{ marginBottom: 20 }}>
          <h3 style={{ marginBottom: 16, fontSize: 16, fontWeight: 700 }}>{section.section}</h3>
          {section.items.map(item => (
            <div key={item.key} className="setting-item">
              <span className="key">{item.key}</span>
              <span className="value">{item.value}</span>
            </div>
          ))}
        </div>
      ))}
    </>
  );
}

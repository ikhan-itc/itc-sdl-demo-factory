import { useState } from 'react';
import { extractScript, type ScriptBlock } from '../api';

export default function Slides() {
  const [pptxPath, setPptxPath] = useState('');
  const [scripts, setScripts] = useState<ScriptBlock[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const handleExtract = async () => {
    if (!pptxPath.trim()) return;
    setLoading(true);
    setError('');
    try {
      const result = await extractScript(pptxPath);
      setScripts(result);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to extract');
    } finally {
      setLoading(false);
    }
  };

  return (
    <>
      <div className="page-header">
        <h2>Slide Script Extraction</h2>
        <p>Extract scripts and content from PowerPoint files</p>
      </div>

      <div className="card" style={{ marginBottom: 24 }}>
        <div className="form-group">
          <label>PPTX File Path</label>
          <input className="form-input" placeholder="C:\path\to\presentation.pptx" value={pptxPath} onChange={e => setPptxPath(e.target.value)} />
        </div>
        <button className="btn btn-primary" onClick={handleExtract} disabled={loading || !pptxPath.trim()}>
          <span className="material-icons-outlined">{loading ? 'hourglass_top' : 'description'}</span>
          {loading ? 'Extracting...' : 'Extract Script'}
        </button>
        {error && <p style={{ color: 'var(--error)', marginTop: 12, fontSize: 14 }}>{error}</p>}
      </div>

      {scripts.length > 0 && (
        <div className="card">
          <h3 style={{ marginBottom: 16, fontSize: 16, fontWeight: 700 }}>Extracted Scripts ({scripts.length} slides)</h3>
          {scripts.map((s, i) => (
            <div key={i} className="slide-entry">
              <div className="slide-entry-header">
                <h4>{s.titleText || `Slide ${i + 1}`}</h4>
                <span className="badge badge-info">{s.slideId}</span>
              </div>
              {s.bulletPoints.length > 0 && (
                <ul style={{ paddingLeft: 20, marginBottom: 8 }}>
                  {s.bulletPoints.map((b, j) => (
                    <li key={j} style={{ fontSize: 14, color: 'var(--text-secondary)', marginBottom: 4 }}>{b}</li>
                  ))}
                </ul>
              )}
              {s.narrationText && (
                <div style={{ background: '#f1f5f9', borderRadius: 6, padding: 12, fontSize: 13 }}>
                  <strong>Narration:</strong> {s.narrationText}
                </div>
              )}
            </div>
          ))}
        </div>
      )}
    </>
  );
}

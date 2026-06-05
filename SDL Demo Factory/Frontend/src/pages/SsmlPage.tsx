import { useState } from 'react';
import { generateSsml, type SlideData } from '../api';

export default function SsmlPage() {
  const [slide, setSlide] = useState<SlideData>({
    slideId: 'slide_1',
    title: '',
    bulletPoints: [''],
    script: '',
    slideNumber: 1,
  });
  const [ssml, setSsml] = useState('');
  const [loading, setLoading] = useState(false);

  const handleGenerate = async () => {
    setLoading(true);
    try {
      const result = await generateSsml(slide);
      setSsml(result);
    } catch (err) {
      setSsml(`Error: ${err instanceof Error ? err.message : err}`);
    } finally {
      setLoading(false);
    }
  };

  const updateBullet = (i: number, value: string) => {
    setSlide(prev => ({
      ...prev,
      bulletPoints: prev.bulletPoints.map((b, idx) => idx === i ? value : b),
    }));
  };

  const addBullet = () => setSlide(prev => ({ ...prev, bulletPoints: [...prev.bulletPoints, ''] }));
  const removeBullet = (i: number) => setSlide(prev => ({ ...prev, bulletPoints: prev.bulletPoints.filter((_, idx) => idx !== i) }));

  return (
    <>
      <div className="page-header">
        <h2>SSML Generator</h2>
        <p>Generate Speech Synthesis Markup Language from slide data</p>
      </div>

      <div className="card" style={{ marginBottom: 24 }}>
        <div className="form-group">
          <label>Slide Title</label>
          <input className="form-input" placeholder="Slide title" value={slide.title ?? ''} onChange={e => setSlide(s => ({ ...s, title: e.target.value }))} />
        </div>

        <div style={{ marginBottom: 16 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
            <label style={{ fontSize: 13, fontWeight: 600 }}>Bullet Points</label>
            <button className="btn btn-outline" onClick={addBullet} style={{ padding: '4px 10px', fontSize: 12 }}>+ Add</button>
          </div>
          {slide.bulletPoints.map((b, i) => (
            <div key={i} style={{ display: 'flex', gap: 8, marginBottom: 8 }}>
              <input className="form-input" placeholder={`Bullet ${i + 1}`} value={b} onChange={e => updateBullet(i, e.target.value)} />
              {slide.bulletPoints.length > 1 && (
                <button className="btn-remove" onClick={() => removeBullet(i)}>
                  <span className="material-icons-outlined" style={{ fontSize: 16 }}>close</span>
                </button>
              )}
            </div>
          ))}
        </div>

        <div className="form-group">
          <label>Script / Speaker Notes (optional)</label>
          <textarea className="form-input" placeholder="Custom narration script..." value={slide.script ?? ''} onChange={e => setSlide(s => ({ ...s, script: e.target.value }))} />
        </div>

        <button className="btn btn-primary" onClick={handleGenerate} disabled={loading}>
          <span className="material-icons-outlined">{loading ? 'hourglass_top' : 'code'}</span>
          {loading ? 'Generating...' : 'Generate SSML'}
        </button>
      </div>

      {ssml && (
        <div className="card">
          <h3 style={{ marginBottom: 12, fontSize: 16, fontWeight: 700 }}>Generated SSML</h3>
          <pre className="console" style={{ whiteSpace: 'pre-wrap', wordBreak: 'break-all' }}>
            {ssml}
          </pre>
        </div>
      )}
    </>
  );
}

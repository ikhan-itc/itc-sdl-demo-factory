import { useState } from 'react';
import { generateSsml, type SlideData } from '../api';

export default function SsmlPage() {
  const [slideId, setSlideId] = useState('');
  const [title, setTitle] = useState('');
  const [bullets, setBullets] = useState('');
  const [script, setScript] = useState('');
  const [slideNum, setSlideNum] = useState('');
  const [ssml, setSsml] = useState('// SSML output will appear here...');
  const [loading, setLoading] = useState(false);

  const handleGenerate = async () => {
    setLoading(true);
    try {
      const slide: SlideData = {
        slideId: slideId || 'slide_1',
        title: title,
        bulletPoints: bullets.split('\n').filter(b => b.trim()),
        script: script,
        slideNumber: parseInt(slideNum) || 1,
      };
      const result = await generateSsml(slide);
      setSsml(result);
    } catch (err) {
      setSsml(`Error: ${err instanceof Error ? err.message : err}`);
    } finally {
      setLoading(false);
    }
  };

  return (
    <>
      <div className="page-header">
        <div>
          <h2><span className="material-icons-outlined">code</span> SSML Generator</h2>
          <div className="breadcrumb">Home / SSML Markup Generator</div>
        </div>
      </div>

      <div className="grid-1-1">
        <div className="card">
          <div className="card-title">
            <div className="ci ci-orange"><span className="material-icons-outlined">code</span></div>
            <h3>SSML Generator</h3>
            <span className="tag">WBS 4.2</span>
          </div>
          <p className="section-desc">Generates SSML markup with bookmark cue tags for neural TTS.</p>
          <label>Slide ID</label>
          <input type="text" placeholder="e.g. slide1" value={slideId} onChange={e => setSlideId(e.target.value)} />
          <label>Slide Title</label>
          <input type="text" placeholder="e.g. Demo Factory Overview" value={title} onChange={e => setTitle(e.target.value)} />
          <label>Bullet Points (one per line)</label>
          <textarea rows={4} placeholder={"Automated narration\nCue-based animations\nReal-time sync"} value={bullets} onChange={e => setBullets(e.target.value)} />
          <label>Narration Script</label>
          <textarea rows={3} placeholder="Welcome to Demo Factory..." value={script} onChange={e => setScript(e.target.value)} />
          <label>Slide Number</label>
          <input type="text" placeholder="1" value={slideNum} onChange={e => setSlideNum(e.target.value)} />
          <div className="btn-group">
            <button className="btn btn-primary" onClick={handleGenerate} disabled={loading}>
              <span className="material-icons-outlined" style={{ fontSize: 16 }}>{loading ? 'hourglass_top' : 'music_note'}</span>
              {loading ? 'Generating...' : 'Generate SSML'}
            </button>
          </div>
        </div>
        <div className="card">
          <div className="card-title">
            <div className="ci ci-green"><span className="material-icons-outlined">data_object</span></div>
            <h3>Generated SSML Output</h3>
          </div>
          <div className="result-box">{ssml}</div>
        </div>
      </div>
    </>
  );
}

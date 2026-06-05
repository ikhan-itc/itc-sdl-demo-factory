import { useState } from 'react';
import { extractScript, type ScriptBlock } from '../api';

export default function Slides() {
  const [pptxPath, setPptxPath] = useState('');
  const [scripts, setScripts] = useState<ScriptBlock[]>([]);
  const [loading, setLoading] = useState(false);
  const [resultText, setResultText] = useState('// Script blocks will appear here...');

  const handleExtract = async () => {
    if (!pptxPath.trim()) return;
    setLoading(true);
    setResultText('');
    try {
      const result = await extractScript(pptxPath);
      setScripts(result);
      setResultText(JSON.stringify(result, null, 2));
    } catch (err) {
      setResultText(`Error: ${err instanceof Error ? err.message : 'Failed to extract'}`);
    } finally {
      setLoading(false);
    }
  };

  return (
    <>
      <div className="page-header">
        <div>
          <h2><span className="material-icons-outlined">description</span> Slides</h2>
          <div className="breadcrumb">Home / Slide Script Extraction</div>
        </div>
      </div>

      <div className="grid-1-1">
        <div className="card">
          <div className="card-title">
            <div className="ci ci-purple"><span className="material-icons-outlined">auto_stories</span></div>
            <h3>Extract Script from PPTX</h3>
            <span className="tag">WBS 4.1</span>
          </div>
          <p className="section-desc">Extracts narration scripts from a PowerPoint file. Returns structured ScriptBlocks with title, bullet points, and cue markers.</p>
          <label>PPTX File Path</label>
          <input type="text" placeholder="e.g. C:\Demos\presentation.pptx" value={pptxPath} onChange={e => setPptxPath(e.target.value)} />
          <button className="btn btn-primary" onClick={handleExtract} disabled={loading || !pptxPath.trim()}>
            <span className="material-icons-outlined" style={{ fontSize: 16 }}>{loading ? 'hourglass_top' : 'search'}</span>
            {loading ? 'Extracting...' : 'Extract Script'}
          </button>
        </div>
        <div className="card">
          <div className="card-title">
            <div className="ci ci-blue"><span className="material-icons-outlined">data_object</span></div>
            <h3>Extracted Script Blocks</h3>
          </div>
          <div className="result-box">{resultText}</div>
        </div>
      </div>
    </>
  );
}

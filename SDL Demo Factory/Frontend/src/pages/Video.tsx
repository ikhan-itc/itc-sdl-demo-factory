import { useState } from 'react';
import { Link } from 'react-router-dom';
import { getMediaUrl } from '../api';

export default function Video() {
  const [videoPath, setVideoPath] = useState('');
  const [videoUrl, setVideoUrl] = useState('');

  const loadVideo = () => {
    if (!videoPath.trim()) return;
    setVideoUrl(getMediaUrl(videoPath));
  };

  return (
    <>
      <div className="page-header">
        <div>
          <h2><span className="material-icons-outlined">videocam</span> Video Output</h2>
          <div className="breadcrumb">Home / Generated Videos</div>
        </div>
      </div>

      {videoUrl ? (
        <div className="video-card">
          <div className="card-title" style={{ padding: '16px 20px', marginBottom: 0, borderBottom: 'none' }}>
            <div className="ci ci-blue"><span className="material-icons-outlined">movie</span></div>
            <h3>Generated Video</h3>
          </div>
          <div style={{ background: '#000' }}>
            <video
              controls
              onLoadedMetadata={e => { e.currentTarget.muted = false; e.currentTarget.volume = 1; }}
              src={videoUrl}
              style={{ width: '100%', display: 'block', maxHeight: 480 }}
            >
              Your browser does not support video playback.
            </video>
          </div>
          <div className="video-controls">
            <a href={videoUrl} download className="btn btn-success">
              <span className="material-icons-outlined" style={{ fontSize: 16 }}>download</span> Download MP4
            </a>
          </div>
        </div>
      ) : (
        <div className="card">
          <div className="empty-state">
            <span className="material-icons-outlined">videocam_off</span>
            <div style={{ fontSize: 13, marginBottom: 16 }}>No videos generated yet. Run the pipeline to produce a narrated video, or load a video file below.</div>
          </div>
          <div style={{ maxWidth: 500, margin: '0 auto' }}>
            <label>Video File Path</label>
            <div style={{ display: 'flex', gap: 8 }}>
              <input type="text" placeholder="Path to .mp4 file" value={videoPath} onChange={e => setVideoPath(e.target.value)} style={{ marginBottom: 0 }} />
              <button className="btn btn-primary" onClick={loadVideo}>
                <span className="material-icons-outlined" style={{ fontSize: 16 }}>play_circle</span> Load
              </button>
            </div>
          </div>
          <div style={{ textAlign: 'center', marginTop: 16 }}>
            <Link to="/pipeline" className="btn btn-primary">Go to Pipeline</Link>
          </div>
        </div>
      )}
    </>
  );
}

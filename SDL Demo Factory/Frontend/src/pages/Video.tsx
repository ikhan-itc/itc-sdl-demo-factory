import { useState } from 'react';

export default function Video() {
  const [videoPath, setVideoPath] = useState('');
  const [videoUrl, setVideoUrl] = useState('');

  const loadVideo = () => {
    if (!videoPath.trim()) return;
    // For local files, use the media endpoint
    setVideoUrl(`/api/media/${encodeURIComponent(videoPath)}`);
  };

  return (
    <>
      <div className="page-header">
        <h2>Video Output</h2>
        <p>Preview and download generated videos</p>
      </div>

      <div className="card" style={{ marginBottom: 24 }}>
        <div className="form-group">
          <label>Video File Path</label>
          <div style={{ display: 'flex', gap: 8 }}>
            <input className="form-input" placeholder="Path to .mp4 file" value={videoPath} onChange={e => setVideoPath(e.target.value)} />
            <button className="btn btn-primary" onClick={loadVideo}>
              <span className="material-icons-outlined">play_circle</span>
              Load
            </button>
          </div>
        </div>
      </div>

      {videoUrl && (
        <div className="card">
          <h3 style={{ marginBottom: 16, fontSize: 16, fontWeight: 700 }}>Video Player</h3>
          <div className="video-container">
            <video controls src={videoUrl}>
              Your browser does not support video playback.
            </video>
          </div>
          <div style={{ marginTop: 16, display: 'flex', gap: 8 }}>
            <a href={videoUrl} download className="btn btn-outline">
              <span className="material-icons-outlined">download</span>
              Download MP4
            </a>
          </div>
        </div>
      )}
    </>
  );
}

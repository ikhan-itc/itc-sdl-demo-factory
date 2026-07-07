import { useState } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { registerUser, verifyEmail, resendCode, loginUser, type AuthResult } from '../api';
import { useAuth } from '../auth/AuthContext';
import './auth.css';

type Mode = 'login' | 'register' | 'verify';

export default function Auth({ initialMode = 'login' }: { initialMode?: Mode }) {
  const navigate = useNavigate();
  const { login } = useAuth();
  const [mode, setMode] = useState<Mode>(initialMode);
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [code, setCode] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [info, setInfo] = useState('');
  const [showPw, setShowPw] = useState(false);

  const succeed = (r: AuthResult) => {
    if (r.token && r.userId && r.email) {
      login(r.token, { userId: r.userId, email: r.email, displayName: r.displayName });
      navigate('/dashboard');
    }
  };

  const handleLogin = async () => {
    setError(''); setInfo(''); setLoading(true);
    try {
      const r = await loginUser(email, password);
      if (r.success) succeed(r);
      else if (r.requiresVerification) { setMode('verify'); setInfo(r.message); }
      else setError(r.message);
    } catch { setError('Sign in failed. Please try again.'); }
    finally { setLoading(false); }
  };

  const handleRegister = async () => {
    setError(''); setInfo(''); setLoading(true);
    try {
      const r = await registerUser(email, password, displayName);
      if (r.requiresVerification) { setMode('verify'); setInfo(r.message); }
      else if (r.success) succeed(r);
      else setError(r.message);
    } catch { setError('Registration failed. Please try again.'); }
    finally { setLoading(false); }
  };

  const handleVerify = async () => {
    setError(''); setInfo(''); setLoading(true);
    try {
      const r = await verifyEmail(email, code);
      if (r.success) succeed(r);
      else setError(r.message);
    } catch { setError('Verification failed. Please try again.'); }
    finally { setLoading(false); }
  };

  const handleResend = async () => {
    setError(''); setInfo('');
    try { const r = await resendCode(email); setInfo(r.message); }
    catch { setError('Could not resend the code.'); }
  };

  const heroFeatures = [
    { ic: 'record_voice_over', text: 'Neural TTS narration' },
    { ic: 'subtitles', text: 'Auto-synced subtitles' },
    { ic: 'movie', text: '1080p MP4, ready to share' },
  ];
  const isVerify = mode === 'verify';
  const primaryAction = mode === 'login' ? handleLogin : mode === 'register' ? handleRegister : handleVerify;

  return (
    <div className="auth-wrap">
      <div className="auth-shell">
        <div className="auth-hero">
          <img src="/images/itc-logo-full.png" alt="ITC Worldwide" className="auth-hero-logo" />
          <h1>Turn slides into narrated videos.</h1>
          <p>Demo Factory automates PowerPoint-to-video with neural narration, subtitles and frame-perfect timing.</p>
          <div className="auth-features">
            {heroFeatures.map(f => (
              <div className="auth-feature" key={f.ic}>
                <span className="af-ic"><span className="material-icons-outlined">{f.ic}</span></span>
                {f.text}
              </div>
            ))}
          </div>
          <div className="auth-hero-foot">Powered by ITC Worldwide</div>
        </div>

        <div className="auth-panel">
          <div className="auth-mobile-logo"><img src="/images/itc-logo-full.png" alt="ITC Worldwide" /></div>
          <div className="auth-title">
            {mode === 'login' ? 'Welcome back' : mode === 'register' ? 'Create your account' : 'Verify your email'}
          </div>
          <div className="auth-sub">
            {mode === 'login' ? 'Sign in to continue to Demo Factory.'
              : mode === 'register' ? 'Start creating narrated demo videos in minutes.'
              : 'One more step to activate your account.'}
          </div>

          {error && <div className="auth-alert error"><span className="material-icons-outlined">error_outline</span><span>{error}</span></div>}
          {info && <div className="auth-alert info"><span className="material-icons-outlined">info</span><span>{info}</span></div>}

          {mode === 'register' && (
            <div className="auth-field">
              <label>Name</label>
              <div className="auth-input-wrap">
                <span className="material-icons-outlined lead-ic">person</span>
                <input className="auth-input" type="text" placeholder="Your name" value={displayName} onChange={e => setDisplayName(e.target.value)} />
              </div>
            </div>
          )}

          {!isVerify && (
            <>
              <div className="auth-field">
                <label>Email</label>
                <div className="auth-input-wrap">
                  <span className="material-icons-outlined lead-ic">mail</span>
                  <input className="auth-input" type="email" autoComplete="email" placeholder="you@company.com"
                    value={email} onChange={e => setEmail(e.target.value)} />
                </div>
              </div>
              <div className="auth-field">
                <label>Password</label>
                <div className="auth-input-wrap">
                  <span className="material-icons-outlined lead-ic">lock</span>
                  <input className="auth-input" type={showPw ? 'text' : 'password'}
                    autoComplete={mode === 'login' ? 'current-password' : 'new-password'}
                    placeholder="At least 8 characters" value={password} onChange={e => setPassword(e.target.value)}
                    onKeyDown={e => { if (e.key === 'Enter') primaryAction(); }} />
                  <button type="button" className="auth-eye" onClick={() => setShowPw(v => !v)} aria-label="Toggle password visibility">
                    <span className="material-icons-outlined" style={{ fontSize: 19 }}>{showPw ? 'visibility_off' : 'visibility'}</span>
                  </button>
                </div>
                {mode === 'register' && <div className="auth-hint">Use 8 or more characters.</div>}
              </div>
            </>
          )}

          {isVerify && (
            <>
              <div className="auth-meta">Enter the 6-digit code we sent to <strong>{email}</strong>.</div>
              <div className="auth-field">
                <input className="auth-code" type="text" inputMode="numeric" maxLength={6} placeholder="000000"
                  value={code} onChange={e => setCode(e.target.value.replace(/\D/g, ''))}
                  onKeyDown={e => { if (e.key === 'Enter') handleVerify(); }} autoFocus />
              </div>
            </>
          )}

          <button className="auth-btn" disabled={loading} onClick={primaryAction}>
            {loading
              ? <><span className="material-icons-outlined" style={{ fontSize: 18 }}>hourglass_top</span> Please wait…</>
              : <>{mode === 'login' ? 'Sign in' : mode === 'register' ? 'Create account' : 'Verify & continue'}
                  <span className="material-icons-outlined" style={{ fontSize: 18 }}>arrow_forward</span></>}
          </button>

          {isVerify && (
            <button className="auth-btn-ghost" onClick={handleResend}>
              <span className="material-icons-outlined" style={{ fontSize: 17 }}>refresh</span> Resend code
            </button>
          )}

          <div className="auth-switch">
            {mode === 'login' ? (
              <>New to Demo Factory? <Link to="/register" onClick={() => setMode('register')}>Create an account</Link></>
            ) : mode === 'register' ? (
              <>Already have an account? <Link to="/login" onClick={() => setMode('login')}>Sign in</Link></>
            ) : (
              <a onClick={() => setMode('login')}>Back to sign in</a>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}

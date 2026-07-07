import { useState } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { registerUser, verifyEmail, resendCode, loginUser, type AuthResult } from '../api';
import { useAuth } from '../auth/AuthContext';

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

  return (
    <div style={{ minHeight: '100vh', display: 'flex', alignItems: 'center', justifyContent: 'center', background: 'var(--bg, #f5f6fa)', padding: 24 }}>
      <div className="card" style={{ width: '100%', maxWidth: 420 }}>
        <div style={{ textAlign: 'center', marginBottom: 20 }}>
          <img src="/images/itc-logo-full.png" alt="ITC Worldwide" style={{ height: 28 }} />
          <h2 style={{ margin: '12px 0 4px' }}>
            {mode === 'login' ? 'Sign in' : mode === 'register' ? 'Create your account' : 'Verify your email'}
          </h2>
          <div className="breadcrumb">Demo Factory · Automated Video Pipeline</div>
        </div>

        {error && <div style={{ background: '#fdecea', color: '#b3261e', padding: '10px 12px', borderRadius: 8, marginBottom: 12, fontSize: 13 }}>{error}</div>}
        {info && <div style={{ background: '#e7f3ff', color: '#0b57d0', padding: '10px 12px', borderRadius: 8, marginBottom: 12, fontSize: 13 }}>{info}</div>}

        {mode === 'register' && (
          <>
            <label>Name</label>
            <input type="text" placeholder="Your name" value={displayName} onChange={e => setDisplayName(e.target.value)} />
          </>
        )}

        {mode !== 'verify' && (
          <>
            <label>Email</label>
            <input type="email" placeholder="you@company.com" value={email} onChange={e => setEmail(e.target.value)} autoComplete="email" />
            <label>Password</label>
            <input type="password" placeholder="At least 8 characters" value={password} onChange={e => setPassword(e.target.value)}
              autoComplete={mode === 'login' ? 'current-password' : 'new-password'}
              onKeyDown={e => { if (e.key === 'Enter') (mode === 'login' ? handleLogin : handleRegister)(); }} />
          </>
        )}

        {mode === 'verify' && (
          <>
            <p className="section-desc">Enter the 6-digit code we sent to <strong>{email}</strong>.</p>
            <label>Verification code</label>
            <input type="text" inputMode="numeric" maxLength={6} placeholder="123456" value={code}
              onChange={e => setCode(e.target.value.replace(/\D/g, ''))}
              onKeyDown={e => { if (e.key === 'Enter') handleVerify(); }}
              style={{ letterSpacing: 6, fontSize: 20, textAlign: 'center' }} />
          </>
        )}

        <button className="btn btn-primary" style={{ width: '100%', justifyContent: 'center', marginTop: 16 }}
          disabled={loading}
          onClick={mode === 'login' ? handleLogin : mode === 'register' ? handleRegister : handleVerify}>
          <span className="material-icons-outlined" style={{ fontSize: 16 }}>{loading ? 'hourglass_top' : 'arrow_forward'}</span>
          {loading ? 'Please wait...' : mode === 'login' ? 'Sign in' : mode === 'register' ? 'Create account' : 'Verify & continue'}
        </button>

        {mode === 'verify' && (
          <button className="btn btn-outline" style={{ width: '100%', justifyContent: 'center', marginTop: 8 }} onClick={handleResend}>
            Resend code
          </button>
        )}

        <div style={{ textAlign: 'center', marginTop: 16, fontSize: 13 }}>
          {mode === 'login' ? (
            <>New here? <Link to="/register" onClick={() => setMode('register')}>Create an account</Link></>
          ) : mode === 'register' ? (
            <>Already have an account? <Link to="/login" onClick={() => setMode('login')}>Sign in</Link></>
          ) : (
            <a onClick={() => setMode('login')} style={{ cursor: 'pointer' }}>Back to sign in</a>
          )}
        </div>
      </div>
    </div>
  );
}

import { BrowserRouter, Routes, Route, Outlet, Navigate, useLocation } from 'react-router-dom';
import Sidebar from './components/Sidebar';
import Landing from './pages/Landing';
import Dashboard from './pages/Dashboard';
import Pipeline from './pages/Pipeline';
import Slides from './pages/Slides';
import SsmlPage from './pages/SsmlPage';
import Video from './pages/Video';
import Settings from './pages/Settings';
import Auth from './pages/Auth';
import { AuthProvider, useAuth } from './auth/AuthContext';

function RequireAuth({ children }: { children: React.ReactNode }) {
  const { isAuthenticated } = useAuth();
  const location = useLocation();
  if (!isAuthenticated) return <Navigate to="/login" replace state={{ from: location }} />;
  return <>{children}</>;
}

function AppLayout() {
  const { user, logout } = useAuth();
  return (
    <>
      <header className="top-header">
        <div className="top-header-inner">
          <div className="top-header-left">
            <div className="header-brand">
              <img src="/images/itc-logo-full.png" alt="ITC Worldwide" style={{ height: 24 }} />
              <div className="brand-text">
                <span className="brand-name">Demo Factory</span>
                <span className="brand-sub">Automated Video Pipeline</span>
              </div>
            </div>
          </div>
          <div className="top-header-right">
            <div className="header-powered"><img src="/images/itc-logo.png" alt="ITC" style={{ height: 14, opacity: 0.7 }} /> Powered by ITC</div>
            {user && (
              <div className="header-chip" style={{ gap: 6 }}>
                <span className="material-icons-outlined" style={{ fontSize: 16 }}>account_circle</span>
                {user.displayName || user.email}
              </div>
            )}
            <button className="btn btn-outline" style={{ padding: '4px 10px' }} onClick={logout}>
              <span className="material-icons-outlined" style={{ fontSize: 16 }}>logout</span> Sign out
            </button>
          </div>
        </div>
      </header>
      <Sidebar />
      <main className="main-content">
        <Outlet />
      </main>
    </>
  );
}

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<Landing />} />
          <Route path="/login" element={<Auth initialMode="login" />} />
          <Route path="/register" element={<Auth initialMode="register" />} />
          <Route element={<RequireAuth><AppLayout /></RequireAuth>}>
            <Route path="/dashboard" element={<Dashboard />} />
            <Route path="/pipeline" element={<Pipeline />} />
            <Route path="/slides" element={<Slides />} />
            <Route path="/ssml" element={<SsmlPage />} />
            <Route path="/video" element={<Video />} />
            <Route path="/settings" element={<Settings />} />
          </Route>
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  );
}

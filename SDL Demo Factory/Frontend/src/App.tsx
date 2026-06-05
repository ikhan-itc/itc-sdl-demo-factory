import { BrowserRouter, Routes, Route, Outlet } from 'react-router-dom';
import Sidebar from './components/Sidebar';
import Landing from './pages/Landing';
import Dashboard from './pages/Dashboard';
import Pipeline from './pages/Pipeline';
import Slides from './pages/Slides';
import SsmlPage from './pages/SsmlPage';
import Video from './pages/Video';
import Settings from './pages/Settings';

function AppLayout() {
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
            <div className="header-chip"><span className="dot"></span> Online</div>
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
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<Landing />} />
        <Route element={<AppLayout />}>
          <Route path="/dashboard" element={<Dashboard />} />
          <Route path="/pipeline" element={<Pipeline />} />
          <Route path="/slides" element={<Slides />} />
          <Route path="/ssml" element={<SsmlPage />} />
          <Route path="/video" element={<Video />} />
          <Route path="/settings" element={<Settings />} />
        </Route>
      </Routes>
    </BrowserRouter>
  );
}

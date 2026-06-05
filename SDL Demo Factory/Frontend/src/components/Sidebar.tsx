import { NavLink } from 'react-router-dom';

const navGroups = [
  { label: 'Main', items: [
    { to: '/dashboard', icon: 'dashboard', text: 'Dashboard' },
    { to: '/pipeline', icon: 'play_circle', text: 'Pipeline' },
  ]},
  { label: 'Tools', items: [
    { to: '/slides', icon: 'description', text: 'Slides' },
    { to: '/ssml', icon: 'code', text: 'SSML Generator' },
    { to: '/video', icon: 'videocam', text: 'Video Output' },
  ]},
  { label: 'System', items: [
    { to: '/settings', icon: 'settings', text: 'Settings' },
  ]},
];

export default function Sidebar() {
  return (
    <nav className="sidebar">
      <div className="sidebar-nav">
        {navGroups.map(group => (
          <div key={group.label} className="nav-group">
            <div className="nav-group-label">{group.label}</div>
            {group.items.map(item => (
              <NavLink
                key={item.to}
                to={item.to}
                className={({ isActive }) => `nav-item${isActive ? ' active' : ''}`}
              >
                <span className="nav-icon"><span className="material-icons-outlined">{item.icon}</span></span>
                <span>{item.text}</span>
              </NavLink>
            ))}
          </div>
        ))}
      </div>
      <div className="sidebar-footer">
        <img src="/images/itc-logo.png" alt="ITC" style={{ height: 18 }} />
        <div className="sidebar-footer-text">
          <strong>ITC Worldwide</strong><br/>Demo Factory v2.0
        </div>
      </div>
    </nav>
  );
}

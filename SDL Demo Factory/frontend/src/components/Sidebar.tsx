import { NavLink } from 'react-router-dom';

const navItems = [
  { label: 'MAIN', items: [
    { to: '/dashboard', icon: 'dashboard', text: 'Dashboard' },
    { to: '/pipeline', icon: 'play_circle', text: 'Pipeline' },
  ]},
  { label: 'TOOLS', items: [
    { to: '/slides', icon: 'slideshow', text: 'Slides' },
    { to: '/ssml', icon: 'record_voice_over', text: 'SSML Generator' },
    { to: '/video', icon: 'smart_display', text: 'Video Output' },
  ]},
  { label: 'SYSTEM', items: [
    { to: '/settings', icon: 'settings', text: 'Settings' },
  ]},
];

export default function Sidebar() {
  return (
    <aside className="sidebar">
      <div className="sidebar-brand">
        <div className="icon">
          <span className="material-icons-outlined">auto_fix_high</span>
        </div>
        <div>
          <h1>Demo Factory</h1>
          <span>SDL Pipeline</span>
        </div>
      </div>
      <nav className="sidebar-nav">
        {navItems.map(group => (
          <div key={group.label}>
            <div className="nav-label">{group.label}</div>
            {group.items.map(item => (
              <NavLink
                key={item.to}
                to={item.to}
                className={({ isActive }) => `nav-item${isActive ? ' active' : ''}`}
              >
                <span className="material-icons-outlined">{item.icon}</span>
                {item.text}
              </NavLink>
            ))}
          </div>
        ))}
      </nav>
    </aside>
  );
}

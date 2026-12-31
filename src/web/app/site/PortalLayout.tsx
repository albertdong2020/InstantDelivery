// 门户外壳：左侧菜单（可以收起），右上角退出。
import { useState } from 'react';
import { Link, NavLink, Outlet } from 'react-router';
import { useSession } from '../shared/Session';
import { pl } from '../text/pl';

const links = [
  { to: '/portal/packages', testid: 'nav-packages', label: pl.navPackages },
  { to: '/portal/send', testid: 'nav-send', label: pl.navSend },
  { to: '/portal/statistics', testid: 'nav-statistics', label: pl.navStatistics },
  { to: '/portal/profile', testid: 'nav-profile', label: pl.navProfile },
];

export function PortalLayout() {
  const { logOut } = useSession();
  const [menuOpen, setMenuOpen] = useState(true);
  return (
    <>
      <nav className="navbar navbar-dark bg-dark">
        <div className="container-fluid">
          <button type="button" className="btn btn-outline-light btn-sm" aria-expanded={menuOpen} onClick={() => setMenuOpen(!menuOpen)}>
            {pl.toggleMenu}
          </button>
          <Link to="/" className="navbar-brand mx-auto">{pl.brand}</Link>
          <button type="button" className="btn btn-outline-light btn-sm" data-testid="logout" onClick={() => void logOut()}>
            {pl.logout}
          </button>
        </div>
      </nav>
      <div className="row g-0">
        {menuOpen && (
          <aside className="col-md-3 col-lg-2 bg-light border-end p-3">
            <ul className="nav flex-column">
              {links.map(({ to, testid, label }) => (
                <li className="nav-item" key={to}>
                  <NavLink to={to} className="nav-link" data-testid={testid}>{label}</NavLink>
                </li>
              ))}
            </ul>
          </aside>
        )}
        <main className="col p-4">
          <Outlet />
        </main>
      </div>
    </>
  );
}

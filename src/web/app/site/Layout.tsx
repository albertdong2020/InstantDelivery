import { Link, Outlet } from 'react-router';
import { pl } from '../text/pl';

// 顶部导航和底部版权，所有公开页共用
export function Layout() {
  return (
    <>
      <nav className="navbar navbar-expand navbar-dark bg-dark">
        <div className="container">
          <Link to="/" className="navbar-brand" data-testid="nav-home">{pl.brand}</Link>
          <ul className="navbar-nav ms-auto">
            <li className="nav-item">
              <Link to="/about" className="nav-link" data-testid="nav-about">{pl.navAbout}</Link>
            </li>
            <li className="nav-item">
              <Link to="/portal" className="nav-link" data-testid="nav-portal">{pl.navPortal}</Link>
            </li>
          </ul>
        </div>
      </nav>
      <Outlet />
      <footer className="container">
        <hr />
        <p>{pl.footer}</p>
      </footer>
    </>
  );
}

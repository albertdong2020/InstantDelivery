// 员工门户外壳：深色顶栏（菜单开关、退出），左侧按分组列出本角色能看的菜单。没登录时到登录页。
import { useState } from 'react';
import { Link, Navigate, NavLink, Outlet } from 'react-router';
import { useSession } from '../shared/Session';
import { pl } from '../text/pl';
import { staffPages } from './menu';

export function StaffLayout() {
  const { status, role, logOut } = useSession();
  const [menuOpen, setMenuOpen] = useState(true);

  if (status !== 'in') {
    return <Navigate to="/staff/login" replace />;
  }
  const visible = staffPages.filter((page) => role !== null && page.roles.includes(role));
  const groups = [...new Set(visible.map((page) => page.group))];

  return (
    <>
      <nav className="navbar navbar-dark bg-dark">
        <div className="container-fluid">
          <button type="button" className="btn btn-outline-light btn-sm" aria-expanded={menuOpen} onClick={() => setMenuOpen(!menuOpen)}>
            {pl.toggleMenu}
          </button>
          <Link to="/staff" className="navbar-brand mx-auto">{pl.brand}</Link>
          <button type="button" className="btn btn-outline-light btn-sm" data-testid="logout" onClick={() => void logOut()}>
            {pl.logout}
          </button>
        </div>
      </nav>
      <div className="row g-0">
        {menuOpen && (
          <aside className="col-md-3 col-lg-2 bg-light border-end p-3">
            {groups.map((group) => (
              <section key={group} className="mb-3">
                <h6 className="text-uppercase text-secondary">{group}</h6>
                <ul className="nav flex-column">
                  {visible.filter((page) => page.group === group).map((page) => (
                    <li className="nav-item" key={page.name}>
                      <NavLink to={`/staff/${page.path}`} className="nav-link" data-testid={`nav-${page.name}`}>{page.label}</NavLink>
                    </li>
                  ))}
                </ul>
              </section>
            ))}
          </aside>
        )}
        <main className="col p-4">
          <Outlet />
        </main>
      </div>
    </>
  );
}

// 门户的最外层：登录状态只允许客户（3）。登录页、注册页也在里面。
import { Outlet } from 'react-router';
import { SessionProvider } from '../shared/Session';
import { role } from '../shared/roles';

const allowed = [role.customer];

export function PortalRoot() {
  return (
    <SessionProvider allowed={allowed}>
      <Outlet />
    </SessionProvider>
  );
}

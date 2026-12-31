// 员工门户的最外层：登录状态允许管理员（0）、快递员（1）、行政员工（2）。登录页也在里面。
import { Outlet } from 'react-router';
import { SessionProvider } from '../shared/Session';
import { role } from '../shared/roles';

const allowed = [role.admin, role.courier, role.clerk];

export function StaffRoot() {
  return (
    <SessionProvider allowed={allowed}>
      <Outlet />
    </SessionProvider>
  );
}

// 页面只给允许的角色看；其他角色回到首页。这只是界面上的方便，权限由 API 查。
import type { ReactNode } from 'react';
import { Navigate } from 'react-router';
import { useSession } from '../shared/Session';

interface Props {
  roles: number[];
  children: ReactNode;
}

export function RequireRole({ roles, children }: Props) {
  const { role } = useSession();
  return role !== null && roles.includes(role) ? children : <Navigate to="/staff" replace />;
}

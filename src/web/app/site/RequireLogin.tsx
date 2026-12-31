// 没登录（包括登录过期）就到登录页。
import { Navigate, Outlet } from 'react-router';
import { useSession } from '../shared/Session';

export function RequireLogin() {
  const { status } = useSession();
  return status === 'in' ? <Outlet /> : <Navigate to="/portal/login" replace />;
}

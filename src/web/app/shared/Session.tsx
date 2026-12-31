// 登录状态。打开页面时调 Account/Roles：200 且角色在允许之内就是已登录；401 是没登录。
// 角色不对时先调 Logout，再当作没登录，不留着别人的 Cookie。
import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import { api, setUnauthorizedHandler } from './api';
import { pl } from '../text/pl';

type Status = 'checking' | 'in' | 'out';

export interface Session {
  status: Status;
  /** 已登录时是允许的角色里的第一个（和老代码的 roles.FirstOrDefault() 一样）；没登录是 null */
  role: number | null;
  logIn: (username: string, password: string) => Promise<boolean>;
  logOut: () => Promise<void>;
}

const SessionContext = createContext<Session | null>(null);

async function fetchRoles(): Promise<number[] | null> {
  try {
    return await api<number[]>('GET', 'Account/Roles');
  } catch {
    return null;
  }
}

async function logOutQuietly(): Promise<void> {
  try {
    await api('POST', 'Account/Logout');
  } catch {
    // 退出失败也当作已经没登录
  }
}

/** allowed 是允许进入的角色（见 shared/roles.ts）。判断做完之前显示“正在加载”，不闪出登录页。 */
export function SessionProvider({ allowed, children }: { allowed: number[]; children: ReactNode }) {
  const [status, setStatus] = useState<Status>('checking');
  const [role, setRole] = useState<number | null>(null);

  useEffect(() => {
    let current = true;
    setUnauthorizedHandler(() => setStatus('out'));
    const check = async () => {
      const roles = await fetchRoles();
      if (!current) {
        return;
      }
      const chosen = roles?.find((r) => allowed.includes(r));
      if (chosen !== undefined) {
        setRole(chosen);
        setStatus('in');
        return;
      }
      if (roles !== null) {
        await logOutQuietly();
      }
      if (current) {
        setStatus('out');
      }
    };
    void check();
    return () => {
      current = false;
      setUnauthorizedHandler(null);
    };
  }, [allowed]);

  const logIn = async (username: string, password: string): Promise<boolean> => {
    try {
      await api('POST', 'Account/Login', new URLSearchParams({ username, password }));
    } catch {
      return false;
    }
    const roles = await fetchRoles();
    const chosen = roles?.find((r) => allowed.includes(r));
    if (chosen !== undefined) {
      setRole(chosen);
      setStatus('in');
      return true;
    }
    await logOutQuietly();
    return false;
  };

  const logOut = async (): Promise<void> => {
    await logOutQuietly();
    setRole(null);
    setStatus('out');
  };

  const session: Session = { status, role, logIn, logOut };
  return (
    <SessionContext.Provider value={session}>
      {status === 'checking' ? <p className="container py-4">{pl.loading}</p> : children}
    </SessionContext.Provider>
  );
}

export function useSession(): Session {
  const session = useContext(SessionContext);
  if (session === null) {
    throw new Error('缺少 SessionProvider');
  }
  return session;
}

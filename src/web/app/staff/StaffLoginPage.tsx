// 员工登录。允许管理员、快递员、行政员工；客户和密码错误给同一句提示（客户那次已经被退出登录）。
// 用户名或密码为空时直接显示提示，不发请求。
import { Navigate } from 'react-router';
import { NoticeBar } from '../shared/NoticeBar';
import { TextField } from '../shared/TextField';
import { useSession } from '../shared/Session';
import { fieldProps, useForm, type Notice } from '../shared/useForm';
import { pl } from '../text/pl';

const initialValues = { username: '', password: '' };
type Values = typeof initialValues;

export function StaffLoginPage() {
  const session = useSession();

  const send = async (values: Values): Promise<Notice | null> => {
    if (values.username === '' || values.password === '') {
      return { kind: 'error', text: pl.loginEmpty };
    }
    if (await session.logIn(values.username, values.password)) {
      return null;
    }
    return { kind: 'error', text: pl.staffLoginFailed };
  };
  const form = useForm(initialValues, () => ({}), send);

  if (session.status === 'in') {
    return <Navigate to="/staff" replace />;
  }
  return (
    <section className="container py-5">
      <div className="row justify-content-center">
        <div className="col-md-5">
          <h4 className="mb-4 text-center">{pl.staffLoginTitle}</h4>
          <form onSubmit={form.submit} noValidate>
            <TextField {...fieldProps(form, 'username')} label={pl.username} />
            <TextField {...fieldProps(form, 'password')} label={pl.password} type="password" />
            <NoticeBar notice={form.notice} />
            <button type="submit" className="btn btn-dark w-100" data-testid="submit" disabled={form.busy}>
              {pl.login}
            </button>
          </form>
        </div>
      </div>
    </section>
  );
}

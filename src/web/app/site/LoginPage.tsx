// 客户登录。只有客户能进；其他角色和密码错误给同一句提示。
import { Link, Navigate, useNavigate } from 'react-router';
import { NoticeBar } from '../shared/NoticeBar';
import { required, type Rule } from '../shared/form';
import { TextField } from '../shared/TextField';
import { useSession } from '../shared/Session';
import { fieldProps, useForm, type Notice } from '../shared/useForm';
import { pl } from '../text/pl';

const initialValues = { username: '', password: '' };
type Values = typeof initialValues;

const rulesOf = (): Record<string, Rule[]> => ({
  username: [required(pl.required)],
  password: [required(pl.required)],
});

export function LoginPage() {
  const session = useSession();
  const navigate = useNavigate();

  const send = async (values: Values): Promise<Notice | null> => {
    if (await session.logIn(values.username, values.password)) {
      navigate('/portal/packages');
      return null;
    }
    return { kind: 'error', text: pl.loginFailed };
  };
  const form = useForm(initialValues, rulesOf, send);

  if (session.status === 'in') {
    return <Navigate to="/portal/packages" replace />;
  }
  return (
    <section className="container py-4">
      <div className="row justify-content-center">
        <div className="col-md-5">
          <form onSubmit={form.submit} noValidate>
            <TextField {...fieldProps(form, 'username')} label={pl.username} />
            <TextField {...fieldProps(form, 'password')} label={pl.password} type="password" />
            <NoticeBar notice={form.notice} />
            <button type="submit" className="btn btn-info w-100" data-testid="submit" disabled={form.busy}>
              {pl.login}
            </button>
          </form>
          <p className="text-center mt-3">
            {pl.noAccount} <Link to="/portal/signup" data-testid="link-signup">{pl.signupLink}</Link>
          </p>
        </div>
      </div>
    </section>
  );
}

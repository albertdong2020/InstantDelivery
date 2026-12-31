// 注册成功：提示并给出去登录的链接。
import { Link } from 'react-router';
import { pl } from '../text/pl';

export function AccountCreatedPage() {
  return (
    <section className="container py-4">
      <h3>{pl.accountCreatedTitle}</h3>
      <hr />
      <p>{pl.accountCreatedText}</p>
      <Link to="/portal/login" className="btn btn-primary" data-testid="link-login">{pl.goToLogin}</Link>
    </section>
  );
}

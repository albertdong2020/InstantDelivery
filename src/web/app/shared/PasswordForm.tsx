// 修改密码：员工门户和客户门户共用。当前密码填错时 API 回答 400（空正文）；其他失败（500、连不上）显示通用的出错提示。
import { api, ApiError } from './api';
import { minLength, required, same, type Rule } from './form';
import { NoticeBar } from './NoticeBar';
import { TextField } from './TextField';
import { fieldProps, useForm, type Notice } from './useForm';
import { pl } from '../text/pl';

const initialValues = { currentPassword: '', newPassword: '', confirmNewPassword: '' };
type Values = typeof initialValues;

const rulesOf = (values: Values): Record<string, Rule[]> => ({
  currentPassword: [required(pl.required), minLength(6, pl.passwordMin)],
  newPassword: [required(pl.required), minLength(6, pl.passwordMin)],
  confirmNewPassword: [
    required(pl.required),
    minLength(6, pl.passwordMin),
    same(values.newPassword, pl.passwordsDiffer),
  ],
});

async function changePassword(values: Values): Promise<Notice | null> {
  try {
    await api('POST', 'Account/ChangePassword', {
      currentPassword: values.currentPassword,
      newPassword: values.newPassword,
      confirmNewPassword: values.confirmNewPassword,
    });
  } catch (error) {
    const wrong = error instanceof ApiError && error.status === 400;
    return { kind: 'error', text: wrong ? pl.wrongPassword : pl.passwordFailed };
  }
  return { kind: 'success', text: pl.passwordChanged };
}

export function PasswordForm() {
  const form = useForm(initialValues, rulesOf, changePassword);
  return (
    <form onSubmit={form.submit} noValidate data-testid="form-password">
      <h5>{pl.passwordChange}</h5>
      <TextField {...fieldProps(form, 'currentPassword')} label={pl.currentPassword} type="password" />
      <TextField {...fieldProps(form, 'newPassword')} label={pl.newPassword} type="password" />
      <TextField {...fieldProps(form, 'confirmNewPassword')} label={pl.confirmNewPassword} type="password" />
      <NoticeBar notice={form.notice} />
      <button type="submit" className="btn btn-primary" data-testid="submit" disabled={form.busy}>
        {pl.changePassword}
      </button>
    </form>
  );
}

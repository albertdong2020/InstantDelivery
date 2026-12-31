// 修改角色的弹窗：用户名、名、姓只读；角色是下拉，保存的正文是角色的数字（Admin 0、Courier 1、AdministrativeEmployee 2、Customer 3）。
// 取消就是什么都不改；保存失败时弹窗不关，显示出错提示。
import { api } from '../shared/api';
import { Dialog } from '../shared/Dialog';
import { NoticeBar } from '../shared/NoticeBar';
import { role } from '../shared/roles';
import { useForm, type Notice } from '../shared/useForm';
import { pl } from '../text/pl';
import type { StaffUser } from './UsersPage';

const roleNumber: Record<string, number> = {
  Admin: role.admin,
  Courier: role.courier,
  AdministrativeEmployee: role.clerk,
  Customer: role.customer,
};

interface Props {
  user: StaffUser;
  onClose: () => void;
  onSaved: () => void;
}

function ReadOnlyField({ name, label, value }: { name: string; label: string; value: string }) {
  const id = `field-${name}`;
  return (
    <div className="mb-3">
      <label htmlFor={id} className="form-label">{label}</label>
      <input id={id} name={name} data-testid={id} className="form-control" value={value} readOnly />
    </div>
  );
}

export function ChangeRoleDialog({ user, onClose, onSaved }: Props) {
  const send = async (values: { role: string }): Promise<Notice | null> => {
    await api('POST', `Users/ChangeRole/${encodeURIComponent(user.userName)}`, roleNumber[values.role]);
    onSaved();
    return null;
  };
  const form = useForm({ role: user.role }, () => ({}), send);

  return (
    <Dialog title={pl.changeRoleTitle}>
      <form onSubmit={form.submit} noValidate>
        <ReadOnlyField name="userName" label={pl.userName} value={user.userName} />
        <ReadOnlyField name="firstName" label={pl.firstName} value={user.firstName ?? ''} />
        <ReadOnlyField name="lastName" label={pl.lastName} value={user.lastName ?? ''} />
        <div className="mb-3">
          <label htmlFor="field-role" className="form-label">{pl.role}</label>
          <select
            id="field-role"
            name="role"
            data-testid="field-role"
            className="form-select"
            value={form.values.role}
            onChange={(event) => form.set('role', event.target.value)}
          >
            {Object.entries(pl.roleNames).map(([value, text]) => (
              <option key={value} value={value}>{text}</option>
            ))}
          </select>
        </div>
        <NoticeBar notice={form.notice} />
        <div className="d-flex justify-content-end gap-2">
          <button type="button" className="btn btn-outline-secondary" data-testid="cancel" onClick={onClose}>
            {pl.cancel}
          </button>
          <button type="submit" className="btn btn-primary" data-testid="submit" disabled={form.busy}>
            {pl.save}
          </button>
        </div>
      </form>
    </Dialog>
  );
}

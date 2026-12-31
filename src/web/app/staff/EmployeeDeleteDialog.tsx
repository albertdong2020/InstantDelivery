// 删除员工前的确认弹窗：“取消”什么都不做；“确定”才发 DELETE。失败时弹窗不关，显示出错提示。
import { useState } from 'react';
import { api } from '../shared/api';
import { Dialog } from '../shared/Dialog';
import { MessageError } from '../shared/Message';
import { pl } from '../text/pl';
import type { Employee } from './employee';

interface Props {
  employee: Employee;
  onClose: () => void;
  onDeleted: () => void;
}

export function EmployeeDeleteDialog({ employee, onClose, onDeleted }: Props) {
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);

  async function confirm() {
    setBusy(true);
    setFailed(false);
    try {
      await api('DELETE', `Employees/${employee.id}`);
      onDeleted();
    } catch {
      setFailed(true);
      setBusy(false);
    }
  }

  return (
    <Dialog title={pl.deleteTitle}>
      <p>{pl.deleteQuestion(`${employee.firstName} ${employee.lastName}`)}</p>
      {failed && <MessageError text={pl.saveFailed} />}
      <div className="d-flex justify-content-end gap-2">
        <button type="button" className="btn btn-outline-secondary" data-testid="cancel" onClick={onClose}>
          {pl.cancel}
        </button>
        <button type="button" className="btn btn-danger" data-testid="submit" disabled={busy} onClick={() => void confirm()}>
          {pl.delete}
        </button>
      </div>
    </Dialog>
  );
}

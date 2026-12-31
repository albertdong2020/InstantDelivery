// 编辑包裹的弹窗：资料只读。下面能做的事看状态：
// 仓库中：选一个负责人分配；配送中：勾选已送达；客户处：入库；留了通知单：退回仓库；其他：只能看。
// “取消”什么都不改；保存失败时弹窗不关，显示出错提示。
import { useEffect, useState, type FormEvent } from 'react';
import { api } from '../shared/api';
import { Dialog } from '../shared/Dialog';
import { MessageError } from '../shared/Message';
import { pl } from '../text/pl';
import { CourierPicker } from './CourierPicker';
import type { Employee } from './employee';
import { PackageFacts } from './PackageFacts';
import type { Package } from './package';

interface Props {
  pkg: Package;
  onClose: () => void;
  onChanged: () => void;
}

export function PackageEditDialog({ pkg, onClose, onChanged }: Props) {
  // null 是还没读到；读到了的时候，employee 是 null 表示没有负责人
  const [courier, setCourier] = useState<{ employee: Employee | null } | null>(null);
  const [chosen, setChosen] = useState<number | null>(null);
  const [delivered, setDelivered] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let current = true;
    api<Employee>('GET', `Packages/${pkg.id}/Employee`)
      .then((employee) => {
        if (current) {
          setCourier({ employee });
        }
      })
      .catch(() => {
        if (current) {
          setError(pl.loadFailed);
        }
      });
    return () => {
      current = false;
    };
  }, [pkg.id]);

  const employee = courier?.employee ?? null;
  const deliverer = employee === null ? '' : `${employee.firstName} ${employee.lastName}`;
  const submits = pkg.status === 'InWarehouse' || pkg.status === 'InDelivery';

  async function run(request: () => Promise<unknown>) {
    setBusy(true);
    setError(null);
    try {
      await request();
      onChanged();
    } catch {
      setError(pl.saveFailed);
      setBusy(false);
    }
  }

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (pkg.status === 'InWarehouse') {
      if (chosen === null) {
        setError(pl.pkNotChosen);
        return;
      }
      void run(() => api('POST', `Packages/Assign/${pkg.id}`, chosen));
    } else if (pkg.status === 'InDelivery') {
      if (!delivered) {
        setError(pl.pkNotDelivered);
        return;
      }
      void run(() => api('POST', 'Packages/MarkAsDelivered', pkg.id));
    }
  }

  return (
    <Dialog title={pl.pkEditTitle}>
      <form onSubmit={submit} noValidate>
        <PackageFacts pkg={pkg} deliverer={deliverer} />
        {pkg.status === 'InWarehouse' && <CourierPicker packageId={pkg.id} chosen={chosen} onChoose={setChosen} />}
        {pkg.status === 'InDelivery' && (
          <div className="form-check mb-3">
            <input
              id="field-delivered"
              name="delivered"
              data-testid="field-delivered"
              type="checkbox"
              className="form-check-input"
              checked={delivered}
              onChange={(event) => setDelivered(event.target.checked)}
            />
            <label htmlFor="field-delivered" className="form-check-label">{pl.pkDelivered}</label>
          </div>
        )}
        {pkg.status === 'AtClientsLocation' && (
          <button
            type="button"
            className="btn btn-primary mb-3"
            data-testid="check-in"
            disabled={busy}
            onClick={() => void run(() => api('POST', `Packages/${pkg.id}/CheckIn`))}
          >
            {pl.pkCheckIn}
          </button>
        )}
        {pkg.status === 'NoticeLeft' && (
          <button
            type="button"
            className="btn btn-primary mb-3"
            data-testid="return-to-warehouse"
            disabled={busy}
            onClick={() => void run(() => api('POST', `Packages/${pkg.id}/ReturnToWarehouse`))}
          >
            {pl.pkReturnToWarehouse}
          </button>
        )}
        {error && <MessageError text={error} />}
        <div className="d-flex justify-content-end gap-2">
          <button type="button" className="btn btn-outline-secondary" data-testid="cancel" onClick={onClose}>
            {pl.cancel}
          </button>
          {submits && (
            <button type="submit" className="btn btn-primary" data-testid="submit" disabled={busy}>
              {pl.save}
            </button>
          )}
        </div>
      </form>
    </Dialog>
  );
}

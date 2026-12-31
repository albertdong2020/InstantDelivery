// 给员工分配车的弹窗。员工姓名只读；勾选“有车”后显示现在的车和空闲车辆的表，点一行选中。
// 没勾选：保存就是收回（不带 vehicleId）。勾选了但没选车：显示出错提示，不发请求。没有改动就保存：保留原来的车。
import { api } from '../shared/api';
import { Dialog } from '../shared/Dialog';
import { NoticeBar } from '../shared/NoticeBar';
import { useForm, type Notice } from '../shared/useForm';
import { pl } from '../text/pl';
import { CheckField } from './CheckField';
import type { EmployeeVehicle } from './VehicleAssignPage';
import { VehiclePicker } from './VehiclePicker';

type AssignValues = { hasVehicle: string; vehicleId: string };

interface Props {
  employee: EmployeeVehicle;
  onClose: () => void;
  onSaved: () => void;
}

export function VehicleAssignDialog({ employee, onClose, onSaved }: Props) {
  const current = employee.vehicle;
  const initial: AssignValues = {
    hasVehicle: current ? 'yes' : '',
    vehicleId: current ? String(current.id) : '',
  };

  const send = async (values: AssignValues): Promise<Notice | null> => {
    const hasVehicle = values.hasVehicle === 'yes';
    if (hasVehicle && values.vehicleId === '') {
      return { kind: 'error', text: pl.vehNotChosen };
    }
    const params = new URLSearchParams({ employeeId: String(employee.id) });
    if (hasVehicle) {
      params.set('vehicleId', values.vehicleId);
    }
    await api('POST', `Employees/ChangeVehicle?${params.toString()}`);
    onSaved();
    return null;
  };
  const form = useForm(initial, () => ({}), send);
  const hasVehicle = form.values.hasVehicle === 'yes';

  return (
    <Dialog title={pl.vehAssignTitle}>
      <form onSubmit={form.submit} noValidate>
        <div className="mb-3">
          <label htmlFor="field-firstName" className="form-label">{pl.firstName}</label>
          <input id="field-firstName" className="form-control" data-testid="field-firstName" value={employee.firstName} readOnly />
        </div>
        <div className="mb-3">
          <label htmlFor="field-lastName" className="form-label">{pl.lastName}</label>
          <input id="field-lastName" className="form-control" data-testid="field-lastName" value={employee.lastName} readOnly />
        </div>
        <CheckField
          name="hasVehicle"
          label={pl.vehHasVehicle}
          checked={hasVehicle}
          onChange={(checked) => form.set('hasVehicle', checked ? 'yes' : '')}
        />
        {hasVehicle && (
          <>
            {current && (
              <p>
                {pl.vehCurrent}: {current.registrationNumber} {current.brand ?? ''} {current.model ?? ''}
              </p>
            )}
            <VehiclePicker selectedId={form.values.vehicleId} onPick={(id) => form.set('vehicleId', String(id))} />
          </>
        )}
        <NoticeBar notice={form.notice} />
        <div className="d-flex justify-content-end gap-2 mt-3">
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

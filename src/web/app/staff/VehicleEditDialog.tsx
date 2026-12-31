// 编辑车辆的弹窗：车牌和型号的七个字段都必填；载重是整数。保存用 PUT Vehicles，型号改动会影响同型号的所有车（已知 bug 13）。
// 取消就是什么都不改；保存失败时弹窗不关，显示出错提示。
import { api } from '../shared/api';
import { Dialog } from '../shared/Dialog';
import { NoticeBar } from '../shared/NoticeBar';
import { TextField } from '../shared/TextField';
import { required } from '../shared/form';
import { fieldProps, useForm, type Notice } from '../shared/useForm';
import { pl } from '../text/pl';
import { VehicleTypeFields } from './VehicleTypeFields';
import { typeBody, typeRules, typeValuesOf, type TypeValues, type Vehicle } from './vehicle';

type EditValues = TypeValues & { registrationNumber: string };

const editRules = { ...typeRules, registrationNumber: [required(pl.required)] };

interface Props {
  vehicle: Vehicle;
  onClose: () => void;
  onSaved: () => void;
}

export function VehicleEditDialog({ vehicle, onClose, onSaved }: Props) {
  const initial: EditValues = { registrationNumber: vehicle.registrationNumber, ...typeValuesOf(vehicle) };

  const send = async (values: EditValues): Promise<Notice | null> => {
    await api('PUT', 'Vehicles', {
      id: vehicle.id,
      registrationNumber: values.registrationNumber,
      vehicleModelId: vehicle.vehicleModelId,
      ...typeBody(values),
    });
    onSaved();
    return null;
  };
  const form = useForm(initial, () => editRules, send);
  const field = (name: keyof EditValues & string) => fieldProps(form, name);
  const typeChange = (name: keyof TypeValues & string, value: string) => form.set(name, value);

  return (
    <Dialog title={pl.vehEditTitle}>
      <form onSubmit={form.submit} noValidate>
        <TextField label={pl.vehRegistration} {...field('registrationNumber')} />
        <VehicleTypeFields values={form.values} errors={form.errors} onChange={typeChange} />
        <p className="text-secondary small">{pl.vehSharedModelNote}</p>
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

// 添加车辆。可以选已有的车型（第一项是空的，必填）；勾选“添加新车型”后换成六个新车型字段，先 POST Vehicles/Models 拿到编号，再 POST Vehicles。
// 成功后回到车辆列表；取消回到员工门户首页。
import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router';
import { api } from '../shared/api';
import { MessageError } from '../shared/Message';
import { NoticeBar } from '../shared/NoticeBar';
import { TextField } from '../shared/TextField';
import { required, type Rule } from '../shared/form';
import { fieldProps, useForm, type Notice } from '../shared/useForm';
import { pl } from '../text/pl';
import { CheckField } from './CheckField';
import { VehicleTypeFields } from './VehicleTypeFields';
import { typeBody, typeRules, type TypeValues, type VehicleModelOption } from './vehicle';

type AddValues = TypeValues & { registrationNumber: string; vehicleModelId: string };

const emptyValues: AddValues = {
  registrationNumber: '',
  vehicleModelId: '',
  brand: '',
  model: '',
  payload: '',
  availableSpaceX: '',
  availableSpaceY: '',
  availableSpaceZ: '',
};

export function VehicleAddPage() {
  const navigate = useNavigate();
  const [newModel, setNewModel] = useState(false);
  const [models, setModels] = useState<VehicleModelOption[]>([]);
  const [modelsFailed, setModelsFailed] = useState(false);

  useEffect(() => {
    let current = true;
    api<VehicleModelOption[]>('GET', 'Vehicles/Models')
      .then((list) => {
        if (current) {
          setModels(list ?? []);
        }
      })
      .catch(() => {
        if (current) {
          setModelsFailed(true);
        }
      });
    return () => {
      current = false;
    };
  }, []);

  // 选已有车型时要选；新车型时六个字段都要填（车型的字段在 typeRules 里）
  const rulesOf = (): Record<string, Rule[]> => (newModel
    ? { ...typeRules, registrationNumber: [required(pl.required)] }
    : { registrationNumber: [required(pl.required)], vehicleModelId: [required(pl.required)] });

  const send = async (values: AddValues): Promise<Notice | null> => {
    let vehicleModelId = Number(values.vehicleModelId);
    if (newModel) {
      const id = await api<number>('POST', 'Vehicles/Models', typeBody(values));
      if (id === null) {
        throw new Error('no vehicle model id');
      }
      vehicleModelId = id;
    }
    await api('POST', 'Vehicles', { registrationNumber: values.registrationNumber, vehicleModelId });
    navigate('/staff/vehicles');
    return null;
  };

  const form = useForm(emptyValues, rulesOf, send);
  const field = (name: 'registrationNumber') => fieldProps(form, name);
  const modelError = form.errors.vehicleModelId;

  return (
    <section>
      <h4 className="mb-3">{pl.menuVehiclesNew}</h4>
      <form onSubmit={form.submit} noValidate>
        <div className="row">
          <div className="col-md-6">
            <TextField label={pl.vehRegistration} {...field('registrationNumber')} />
            <CheckField name="newModel" label={pl.vehNewModel} checked={newModel} onChange={setNewModel} />
            {!newModel && (
              <div className="mb-3">
                <label htmlFor="field-vehicleModelId" className="form-label">{pl.vehModelSelect}</label>
                <select
                  id="field-vehicleModelId"
                  name="vehicleModelId"
                  data-testid="field-vehicleModelId"
                  className={modelError ? 'form-select is-invalid' : 'form-select'}
                  value={form.values.vehicleModelId}
                  onChange={(event) => form.set('vehicleModelId', event.target.value)}
                >
                  <option value="" />
                  {models.map((item) => (
                    <option key={item.id} value={String(item.id)}>{`${item.brand} ${item.model}`}</option>
                  ))}
                </select>
                {modelError && <div className="invalid-feedback d-block" data-testid="error-vehicleModelId">{modelError}</div>}
              </div>
            )}
            {modelsFailed && <MessageError text={pl.loadFailed} />}
          </div>
          {newModel && (
            <div className="col-md-6">
              <VehicleTypeFields
                values={form.values}
                errors={form.errors}
                onChange={(name, value) => form.set(name, value)}
              />
            </div>
          )}
        </div>
        <NoticeBar notice={form.notice} />
        <div className="d-flex gap-2">
          <button type="submit" className="btn btn-primary" data-testid="submit" disabled={form.busy}>
            {pl.vehAddSubmit}
          </button>
          <button type="button" className="btn btn-outline-secondary" data-testid="cancel" onClick={() => navigate('/staff')}>
            {pl.cancel}
          </button>
        </div>
      </form>
    </section>
  );
}

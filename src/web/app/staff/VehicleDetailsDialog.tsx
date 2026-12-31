// 车的详情（只读）：每个值的元素 data-testid 是 value-<字段名>。“关闭”就是关掉弹窗。
import { Dialog } from '../shared/Dialog';
import { pl } from '../text/pl';
import type { Vehicle } from './vehicle';

interface Props {
  vehicle: Vehicle;
  onClose: () => void;
}

export function VehicleDetailsDialog({ vehicle, onClose }: Props) {
  const rows: { name: keyof Vehicle & string; label: string; value: string }[] = [
    { name: 'registrationNumber', label: pl.vehRegistration, value: vehicle.registrationNumber },
    { name: 'brand', label: pl.vehBrand, value: vehicle.brand ?? '' },
    { name: 'model', label: pl.vehModel, value: vehicle.model ?? '' },
    { name: 'payload', label: pl.vehPayload, value: String(vehicle.payload) },
    { name: 'availableSpaceX', label: pl.vehDimX, value: String(vehicle.availableSpaceX) },
    { name: 'availableSpaceY', label: pl.vehDimY, value: String(vehicle.availableSpaceY) },
    { name: 'availableSpaceZ', label: pl.vehDimZ, value: String(vehicle.availableSpaceZ) },
  ];
  return (
    <Dialog title={pl.vehDetailsTitle}>
      <dl className="row mb-3">
        {rows.map(({ name, label, value }) => (
          <div className="row" key={name}>
            <dt className="col-sm-5">{label}</dt>
            <dd className="col-sm-7" data-testid={`value-${name}`}>{value}</dd>
          </div>
        ))}
      </dl>
      <div className="d-flex justify-content-end">
        <button type="button" className="btn btn-outline-secondary" data-testid="cancel" onClick={onClose}>
          {pl.vehClose}
        </button>
      </div>
    </Dialog>
  );
}

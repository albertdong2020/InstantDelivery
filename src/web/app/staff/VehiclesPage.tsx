// 车辆列表：分页、三个筛选（车牌、马克、型号）、每行“编辑”“删除”。
import { useState } from 'react';
import { MessageError } from '../shared/Message';
import { PageBar } from '../shared/PageBar';
import { usePage } from '../shared/usePage';
import { pl } from '../text/pl';
import { VehicleDeleteDialog } from './VehicleDeleteDialog';
import { VehicleEditDialog } from './VehicleEditDialog';
import type { Vehicle } from './vehicle';

const pageSizes = [10, 20, 30, 40, 50, 100];

type FilterName = 'registrationNumber' | 'brand' | 'model';
const filterFields: { name: FilterName; param: string; label: string }[] = [
  { name: 'registrationNumber', param: 'RegistrationNumber', label: pl.vehRegistration },
  { name: 'brand', param: 'Brand', label: pl.vehBrand },
  { name: 'model', param: 'Model', label: pl.vehModel },
];
const noFilters: Record<FilterName, string> = { registrationNumber: '', brand: '', model: '' };

export function VehiclesPage() {
  const [pageSize, setPageSize] = useState(30);
  const [filters, setFilters] = useState(noFilters);
  const [editing, setEditing] = useState<Vehicle | null>(null);
  const [deleting, setDeleting] = useState<Vehicle | null>(null);
  const [version, setVersion] = useState(0);
  const params = Object.fromEntries(filterFields.map(({ name, param }) => [param, filters[name]]));
  const page = usePage<Vehicle>('Vehicles/Page', { pageSize, filters: params, version });
  const reload = () => setVersion(version + 1);

  return (
    <section>
      <h4 className="mb-3">{pl.menuGeneral}</h4>
      <div className="row g-2 mb-3">
        {filterFields.map(({ name, label }) => (
          <div className="col-md-4" key={name}>
            <label htmlFor={`filter-${name}`} className="form-label">{label}</label>
            <input
              id={`filter-${name}`}
              name={`filter-${name}`}
              data-testid={`filter-${name}`}
              className="form-control"
              value={filters[name]}
              onChange={(event) => setFilters((previous) => ({ ...previous, [name]: event.target.value }))}
            />
          </div>
        ))}
      </div>
      {page.failed && <MessageError text={pl.loadFailed} />}
      <div className="table-responsive">
        <table className="table table-hover align-middle">
          <thead>
            <tr>
              <th scope="col">{pl.vehRegistration}</th>
              <th scope="col">{pl.vehBrand}</th>
              <th scope="col">{pl.vehModel}</th>
              <th scope="col">{pl.vehPayload}</th>
              <th scope="col">{pl.vehDimX}</th>
              <th scope="col">{pl.vehDimY}</th>
              <th scope="col">{pl.vehDimZ}</th>
              <th scope="col" />
            </tr>
          </thead>
          <tbody>
            {page.rows.map((vehicle) => (
              <tr key={vehicle.id} data-testid="row" data-id={vehicle.id}>
                <td data-testid="cell-registrationNumber">{vehicle.registrationNumber}</td>
                <td data-testid="cell-brand">{vehicle.brand ?? ''}</td>
                <td data-testid="cell-model">{vehicle.model ?? ''}</td>
                <td data-testid="cell-payload">{vehicle.payload}</td>
                <td data-testid="cell-availableSpaceX">{vehicle.availableSpaceX}</td>
                <td data-testid="cell-availableSpaceY">{vehicle.availableSpaceY}</td>
                <td data-testid="cell-availableSpaceZ">{vehicle.availableSpaceZ}</td>
                <td className="text-end text-nowrap">
                  <button type="button" className="btn btn-sm btn-outline-primary me-1" data-testid="edit" onClick={() => setEditing(vehicle)}>
                    {pl.edit}
                  </button>
                  <button type="button" className="btn btn-sm btn-outline-danger" data-testid="delete" onClick={() => setDeleting(vehicle)}>
                    {pl.delete}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {editing === null && deleting === null && (
        <PageBar
          pageIndex={page.pageIndex}
          pageCount={page.pageCount}
          onPageChange={page.setPageIndex}
          pageSize={pageSize}
          pageSizes={pageSizes}
          onPageSizeChange={setPageSize}
        />
      )}
      {editing !== null && (
        <VehicleEditDialog
          vehicle={editing}
          onClose={() => setEditing(null)}
          onSaved={() => {
            setEditing(null);
            reload();
          }}
        />
      )}
      {deleting !== null && (
        <VehicleDeleteDialog
          vehicle={deleting}
          onClose={() => setDeleting(null)}
          onDeleted={() => {
            setDeleting(null);
            reload();
          }}
        />
      )}
    </section>
  );
}

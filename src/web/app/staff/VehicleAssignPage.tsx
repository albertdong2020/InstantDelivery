// 车辆分配：员工列表（姓名和现在的车），三个筛选同员工列表，每行“编辑”打开分配弹窗。
// 弹窗开着时，后面列表的分页条不渲染，否则同一个 data-testid 有两份。
import { useState } from 'react';
import { MessageError } from '../shared/Message';
import { PageBar } from '../shared/PageBar';
import { usePage } from '../shared/usePage';
import { pl } from '../text/pl';
import { EmployeeFilters, filterParams, noFilters, type FilterValues } from './EmployeeFilters';
import { VehicleAssignDialog } from './VehicleAssignDialog';
import type { Vehicle } from './vehicle';

const pageSizes = [10, 20, 30, 40, 50, 100];

/** 员工和他现在的车（Employees/Vehicles/Page 的一项）；没有车时 vehicle 是 null */
export interface EmployeeVehicle {
  id: number;
  firstName: string;
  lastName: string;
  vehicle: Vehicle | null;
}

export function VehicleAssignPage() {
  const [pageSize, setPageSize] = useState(30);
  const [filters, setFilters] = useState<FilterValues>(noFilters);
  const [editing, setEditing] = useState<EmployeeVehicle | null>(null);
  const [version, setVersion] = useState(0);
  const page = usePage<EmployeeVehicle>('Employees/Vehicles/Page', { pageSize, filters: filterParams(filters), version });
  const reload = () => setVersion(version + 1);

  return (
    <section>
      <h4 className="mb-3">{pl.menuVehiclesAssign}</h4>
      <EmployeeFilters values={filters} onChange={(name, value) => setFilters((previous) => ({ ...previous, [name]: value }))} />
      {page.failed && <MessageError text={pl.loadFailed} />}
      <div className="table-responsive">
        <table className="table table-hover align-middle">
          <thead>
            <tr>
              {/* 手机上姓和名合成一列，给“编辑”按钮留出位置 */}
              <th scope="col">{pl.firstName}<span className="d-md-none"> / {pl.lastName}</span></th>
              <th scope="col" className="d-none d-md-table-cell">{pl.lastName}</th>
              <th scope="col">{pl.vehRegistration}</th>
              <th scope="col" className="d-none d-md-table-cell">{pl.vehBrand}</th>
              <th scope="col" className="d-none d-md-table-cell">{pl.vehModel}</th>
              <th scope="col" />
            </tr>
          </thead>
          <tbody>
            {page.rows.map((employee) => (
              <tr key={employee.id} data-testid="row" data-id={employee.id}>
                <td>
                  <span data-testid="cell-firstName">{employee.firstName}</span>
                  <span className="d-md-none"> {employee.lastName}</span>
                </td>
                <td data-testid="cell-lastName" className="d-none d-md-table-cell">{employee.lastName}</td>
                <td data-testid="cell-registrationNumber">{employee.vehicle?.registrationNumber ?? ''}</td>
                <td data-testid="cell-brand" className="d-none d-md-table-cell">{employee.vehicle?.brand ?? ''}</td>
                <td data-testid="cell-model" className="d-none d-md-table-cell">{employee.vehicle?.model ?? ''}</td>
                <td className="text-end">
                  <button type="button" className="btn btn-sm btn-outline-primary" data-testid="edit" onClick={() => setEditing(employee)}>
                    {pl.edit}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {editing === null && (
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
        <VehicleAssignDialog
          employee={editing}
          onClose={() => setEditing(null)}
          onSaved={() => {
            setEditing(null);
            reload();
          }}
        />
      )}
    </section>
  );
}

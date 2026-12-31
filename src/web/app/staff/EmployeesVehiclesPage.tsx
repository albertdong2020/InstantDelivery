// 员工用车（只读）：每个快递员和他的车。“显示详情”打开车的详情；没有车时按钮禁用。
import { useState } from 'react';
import { MessageError } from '../shared/Message';
import { PageBar } from '../shared/PageBar';
import { usePage } from '../shared/usePage';
import { pl } from '../text/pl';
import type { EmployeeVehicle } from './VehicleAssignPage';
import { VehicleDetailsDialog } from './VehicleDetailsDialog';
import type { Vehicle } from './vehicle';

const pageSizes = [10, 20, 30, 40, 50, 100];

export function EmployeesVehiclesPage() {
  const [pageSize, setPageSize] = useState(30);
  const [showing, setShowing] = useState<Vehicle | null>(null);
  const page = usePage<EmployeeVehicle>('Employees/Vehicles/Page', { pageSize });

  return (
    <section>
      <h4 className="mb-3">{pl.menuEmployeesVehicles}</h4>
      {page.failed && <MessageError text={pl.loadFailed} />}
      <div className="table-responsive">
        <table className="table table-hover align-middle">
          <thead>
            <tr>
              <th scope="col">{pl.firstName}</th>
              <th scope="col">{pl.lastName}</th>
              <th scope="col">{pl.vehRegistration}</th>
              <th scope="col">{pl.vehBrand}</th>
              <th scope="col">{pl.vehModel}</th>
              <th scope="col" />
            </tr>
          </thead>
          <tbody>
            {page.rows.map((employee) => (
              <tr key={employee.id} data-testid="row" data-id={employee.id}>
                <td data-testid="cell-firstName">{employee.firstName}</td>
                <td data-testid="cell-lastName">{employee.lastName}</td>
                <td data-testid="cell-registrationNumber">{employee.vehicle?.registrationNumber ?? ''}</td>
                <td data-testid="cell-brand">{employee.vehicle?.brand ?? ''}</td>
                <td data-testid="cell-model">{employee.vehicle?.model ?? ''}</td>
                <td className="text-end">
                  <button
                    type="button"
                    className="btn btn-sm btn-outline-primary"
                    data-testid="details"
                    disabled={employee.vehicle === null}
                    onClick={() => setShowing(employee.vehicle)}
                  >
                    {pl.vehDetails}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <PageBar
        pageIndex={page.pageIndex}
        pageCount={page.pageCount}
        onPageChange={page.setPageIndex}
        pageSize={pageSize}
        pageSizes={pageSizes}
        onPageSizeChange={setPageSize}
      />
      {showing !== null && <VehicleDetailsDialog vehicle={showing} onClose={() => setShowing(null)} />}
    </section>
  );
}

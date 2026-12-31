// 员工列表：分页、排序、三个筛选。每行一个“编辑”“删除”；双击行也是编辑。
// 角色在老界面里是“Pozycja”，不能排序，所以没有表头的排序按钮。
import { useState } from 'react';
import { MessageError } from '../shared/Message';
import { PageBar } from '../shared/PageBar';
import { SortHeader, nextSort, type Sort } from '../shared/SortHeader';
import { usePage } from '../shared/usePage';
import { pl } from '../text/pl';
import { EmployeeDeleteDialog } from './EmployeeDeleteDialog';
import { EmployeeEditDialog } from './EmployeeEditDialog';
import { EmployeeFilters, filterParams, noFilters, type FilterValues } from './EmployeeFilters';
import { showDate, type Employee } from './employee';

const pageSizes = [10, 20, 30, 40, 50, 100];

export function EmployeesPage() {
  const [pageSize, setPageSize] = useState(30);
  const [sort, setSort] = useState<Sort | undefined>(undefined);
  const [filters, setFilters] = useState<FilterValues>(noFilters);
  const [editing, setEditing] = useState<Employee | null>(null);
  const [deleting, setDeleting] = useState<Employee | null>(null);
  const [version, setVersion] = useState(0);
  const page = usePage<Employee>('Employees/Page', { pageSize, sort, filters: filterParams(filters), version });

  const changeFilter = (name: keyof FilterValues, value: string) => setFilters((previous) => ({ ...previous, [name]: value }));
  const sortBy = (property: string) => setSort((previous) => nextSort(previous, property));
  const reload = () => setVersion(version + 1);

  return (
    <section>
      <h4 className="mb-3">{pl.menuGeneral}</h4>
      <EmployeeFilters values={filters} onChange={changeFilter} />
      {page.failed && <MessageError text={pl.loadFailed} />}
      <div className="table-responsive">
        <table className="table table-hover align-middle">
          <thead>
            <tr>
              <SortHeader property="FirstName" label={pl.firstName} sort={sort} onSort={sortBy} />
              <SortHeader property="LastName" label={pl.lastName} sort={sort} onSort={sortBy} />
              <SortHeader property="DateOfBirth" label={pl.dateOfBirth} sort={sort} onSort={sortBy} />
              <SortHeader property="HireDate" label={pl.hireDate} sort={sort} onSort={sortBy} />
              <SortHeader property="PhoneNumber" label={pl.phoneNumber} sort={sort} onSort={sortBy} />
              <SortHeader property="Email" label={pl.email} sort={sort} onSort={sortBy} />
              <th scope="col">{pl.position}</th>
              <th scope="col" />
            </tr>
          </thead>
          <tbody>
            {page.rows.map((employee) => (
              <tr key={employee.id} data-testid="row" data-id={employee.id} onDoubleClick={() => setEditing(employee)}>
                <td data-testid="cell-firstName">{employee.firstName}</td>
                <td data-testid="cell-lastName">{employee.lastName}</td>
                <td data-testid="cell-dateOfBirth">{showDate(employee.dateOfBirth)}</td>
                <td data-testid="cell-hireDate">{showDate(employee.hireDate)}</td>
                <td data-testid="cell-phoneNumber">{employee.phoneNumber ?? ''}</td>
                <td data-testid="cell-email">{employee.email ?? ''}</td>
                <td data-testid="cell-role">{employee.role === null ? '' : pl.roleNames[employee.role]}</td>
                <td className="text-end text-nowrap">
                  <button type="button" className="btn btn-sm btn-outline-primary me-1" data-testid="edit" onClick={() => setEditing(employee)}>
                    {pl.edit}
                  </button>
                  <button type="button" className="btn btn-sm btn-outline-danger" data-testid="delete" onClick={() => setDeleting(employee)}>
                    {pl.delete}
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
      {editing !== null && (
        <EmployeeEditDialog
          employee={editing}
          onClose={() => setEditing(null)}
          onSaved={() => {
            setEditing(null);
            reload();
          }}
        />
      )}
      {deleting !== null && (
        <EmployeeDeleteDialog
          employee={deleting}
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

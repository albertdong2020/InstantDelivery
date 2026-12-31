// 分配包裹时选负责人：只列出能装下这件包裹的员工（API 决定），每行一人，点一下选中。没有人可选时说明原因。
import { MessageError } from '../shared/Message';
import { PageBar } from '../shared/PageBar';
import { usePage } from '../shared/usePage';
import { pl } from '../text/pl';
import type { Employee } from './employee';

interface Props {
  packageId: number;
  chosen: number | null;
  onChoose: (employeeId: number) => void;
}

export function CourierPicker({ packageId, chosen, onChoose }: Props) {
  const page = usePage<Employee>('Packages/AvailableEmployees/Page', {
    pageSize: 30,
    filters: { packageId: String(packageId) },
  });

  return (
    <section className="mb-3">
      <h6>{pl.pkPickCourier}</h6>
      {page.failed && <MessageError text={pl.loadFailed} />}
      {!page.failed && page.rows.length === 0 && <p className="text-secondary">{pl.pkNoCourier}</p>}
      <div className="overflow-auto" style={{ maxHeight: '18rem' }}>
        <table className="table table-sm table-hover mb-0">
          <thead>
            <tr>
              <th scope="col">{pl.firstName}</th>
              <th scope="col">{pl.lastName}</th>
            </tr>
          </thead>
          <tbody>
            {page.rows.map((employee) => (
              <tr
                key={employee.id}
                data-testid="option"
                data-id={employee.id}
                className={chosen === employee.id ? 'table-active' : undefined}
                style={{ cursor: 'pointer' }}
                aria-selected={chosen === employee.id}
                onClick={() => onChoose(employee.id)}
              >
                <td>{employee.firstName}</td>
                <td>{employee.lastName}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <PageBar pageIndex={page.pageIndex} pageCount={page.pageCount} onPageChange={page.setPageIndex} />
    </section>
  );
}

// 包裹列表的三个筛选：编号、负责人的编号、状态。边输入边查（见 shared/usePage.ts）。
// 快递员的任务列表只有编号和状态两个，withEmployee 设为 false。
import { pl } from '../text/pl';
import { type PackageFilters, type StatusFilter } from './package';

interface Props {
  values: PackageFilters;
  onChange: (name: keyof PackageFilters, value: string) => void;
  withEmployee?: boolean;
}

const statuses = Object.entries(pl.pkFilterStatuses) as [StatusFilter, string][];

export function PackageFilterFields({ values, onChange, withEmployee = true }: Props) {
  const column = withEmployee ? 'col-md-4' : 'col-md-6';
  return (
    <div className="row g-2 mb-3">
      <div className={column}>
        <label htmlFor="filter-id" className="form-label">{pl.colId}</label>
        <input
          id="filter-id"
          name="filter-id"
          data-testid="filter-id"
          className="form-control"
          value={values.id}
          onChange={(event) => onChange('id', event.target.value)}
        />
      </div>
      {withEmployee && (
        <div className={column}>
          <label htmlFor="filter-employeeId" className="form-label">{pl.pkEmployeeFilter}</label>
          <input
            id="filter-employeeId"
            name="filter-employeeId"
            data-testid="filter-employeeId"
            className="form-control"
            value={values.employeeId}
            onChange={(event) => onChange('employeeId', event.target.value)}
          />
        </div>
      )}
      <div className={column}>
        <label htmlFor="filter-status" className="form-label">{pl.colStatus}</label>
        <select
          id="filter-status"
          name="filter-status"
          data-testid="filter-status"
          className="form-select"
          value={values.status}
          onChange={(event) => onChange('status', event.target.value)}
        >
          {statuses.map(([code, text]) => (
            <option key={code} value={code}>{text}</option>
          ))}
        </select>
      </div>
    </div>
  );
}

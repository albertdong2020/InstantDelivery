// 员工列表和经手包裹页共用的三个筛选框：姓、名、邮箱。边输入边查（见 shared/usePage.ts）。
import { pl } from '../text/pl';

export interface FilterValues {
  lastName: string;
  firstName: string;
  email: string;
}

export const noFilters: FilterValues = { lastName: '', firstName: '', email: '' };

/** 发给 API 的筛选参数名：首字母大写 */
export const filterParams = (values: FilterValues): Record<string, string> => ({
  LastName: values.lastName,
  FirstName: values.firstName,
  Email: values.email,
});

const fields: { name: keyof FilterValues; label: string }[] = [
  { name: 'lastName', label: pl.lastName },
  { name: 'firstName', label: pl.firstName },
  { name: 'email', label: pl.email },
];

interface Props {
  values: FilterValues;
  onChange: (name: keyof FilterValues, value: string) => void;
}

export function EmployeeFilters({ values, onChange }: Props) {
  return (
    <div className="row g-2 mb-3">
      {fields.map(({ name, label }) => (
        <div className="col-md-4" key={name}>
          <label htmlFor={`filter-${name}`} className="form-label">{label}</label>
          <input
            id={`filter-${name}`}
            name={`filter-${name}`}
            data-testid={`filter-${name}`}
            className="form-control"
            value={values[name]}
            onChange={(event) => onChange(name, event.target.value)}
          />
        </div>
      ))}
    </div>
  );
}

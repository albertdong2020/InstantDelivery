// 添加员工。字段照老界面（住址六项 API 不收，不放）。邮箱必填：新员工的密码发到这个邮箱。
// 成功后回到员工列表；取消回到员工门户首页。
import { useNavigate } from 'react-router';
import { api } from '../shared/api';
import { NoticeBar } from '../shared/NoticeBar';
import { TextField } from '../shared/TextField';
import { orNull, required, type Rule } from '../shared/form';
import { fieldProps, useForm, type Notice } from '../shared/useForm';
import { pl } from '../text/pl';
import { CommentsField, GenderField } from './EmployeeFields';
import { emailRules, middleNameRule, nameRules, phoneRule, salaryOf, salaryRule } from './employee';

export type AddValues = {
  firstName: string;
  lastName: string;
  role: string;
  gender: string;
  dateOfBirth: string;
  hireDate: string;
  phoneNumber: string;
  salary: string;
  email: string;
  pesel: string;
  motherName: string;
  fatherName: string;
  comments: string;
};

const addRules: Record<keyof AddValues, Rule[]> = {
  firstName: nameRules(pl.badFirstName),
  lastName: nameRules(pl.badLastName),
  role: [required(pl.required)],
  gender: [],
  dateOfBirth: [],
  hireDate: [],
  phoneNumber: [phoneRule],
  salary: [salaryRule],
  email: emailRules,
  pesel: [],
  motherName: [middleNameRule],
  fatherName: [middleNameRule],
  comments: [],
};

/** 添加员工时可选的角色：客户不在这里（审查意见，2026-12-31）。 */
const staffRoles = Object.entries(pl.roleNames).filter(([code]) => code !== 'Customer');

const emptyValues: AddValues = {
  firstName: '',
  lastName: '',
  role: '',
  gender: 'Male',
  dateOfBirth: '',
  hireDate: '',
  phoneNumber: '',
  salary: '',
  email: '',
  pesel: '',
  motherName: '',
  fatherName: '',
  comments: '',
};

/** 发给 API 的正文：选填没填的传 null，只有工资没填传 0 */
function addBody(values: AddValues) {
  return {
    firstName: values.firstName,
    lastName: values.lastName,
    role: values.role,
    gender: values.gender,
    dateOfBirth: orNull(values.dateOfBirth),
    hireDate: orNull(values.hireDate),
    phoneNumber: orNull(values.phoneNumber),
    salary: salaryOf(values.salary),
    email: values.email,
    pesel: orNull(values.pesel),
    motherName: orNull(values.motherName),
    fatherName: orNull(values.fatherName),
    comments: orNull(values.comments),
  };
}

export function EmployeeAddPage() {
  const navigate = useNavigate();
  const send = async (values: AddValues): Promise<Notice | null> => {
    await api('POST', 'Employees', addBody(values));
    navigate('/staff/employees');
    return null;
  };
  const form = useForm(emptyValues, () => addRules, send);
  const field = (name: keyof AddValues & string) => fieldProps(form, name);
  const roleError = form.errors.role;

  return (
    <section>
      <h4 className="mb-3">{pl.menuEmployeesNew}</h4>
      <form onSubmit={form.submit} noValidate>
        <div className="row">
          <div className="col-md-6">
            <TextField label={pl.firstName} {...field('firstName')} />
            <TextField label={pl.lastName} {...field('lastName')} />
            <div className="mb-3">
              <label htmlFor="field-role" className="form-label">{pl.position}</label>
              <select
                id="field-role"
                name="role"
                data-testid="field-role"
                className={roleError ? 'form-select is-invalid' : 'form-select'}
                value={form.values.role}
                onChange={(event) => form.set('role', event.target.value)}
              >
                <option value="" />
                {staffRoles.map(([code, text]) => (
                  <option key={code} value={code}>{text}</option>
                ))}
              </select>
              {roleError && <div className="invalid-feedback d-block" data-testid="error-role">{roleError}</div>}
            </div>
            <GenderField value={form.values.gender} onChange={(value) => form.set('gender', value)} />
            <TextField label={pl.dateOfBirth} type="date" {...field('dateOfBirth')} />
            <TextField label={pl.hireDate} type="date" {...field('hireDate')} />
            <TextField label={pl.motherName} {...field('motherName')} />
            <TextField label={pl.fatherName} {...field('fatherName')} />
          </div>
          <div className="col-md-6">
            <TextField label={pl.email} type="email" {...field('email')} />
            <TextField label={pl.phoneNumber} {...field('phoneNumber')} />
            <TextField label={pl.pesel} {...field('pesel')} />
            <TextField label={pl.salary} inputMode="decimal" {...field('salary')} />
            <CommentsField value={form.values.comments} onChange={(value) => form.set('comments', value)} />
            <p className="text-secondary small">{pl.passwordMailNote}</p>
          </div>
        </div>
        <NoticeBar notice={form.notice} />
        <div className="d-flex gap-2">
          <button type="submit" className="btn btn-primary" data-testid="submit" disabled={form.busy}>
            {pl.employeeAddSubmit}
          </button>
          <button type="button" className="btn btn-outline-secondary" data-testid="cancel" onClick={() => navigate('/staff')}>
            {pl.cancel}
          </button>
        </div>
      </form>
    </section>
  );
}

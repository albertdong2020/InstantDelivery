// 编辑员工的弹窗：老界面的七个字段，加上邮箱（人的新决定，可以留空）。取消就是什么都不改；保存失败时弹窗不关，显示出错提示。
// PUT 会替换整个员工，弹窗里没有的字段（PESEL、入职日期、角色）由 employeeBody 原样送回。
import { api } from '../shared/api';
import { Dialog } from '../shared/Dialog';
import { NoticeBar } from '../shared/NoticeBar';
import { TextField } from '../shared/TextField';
import { fieldProps, useForm, type Notice } from '../shared/useForm';
import { pl } from '../text/pl';
import { CommentsField, GenderField } from './EmployeeFields';
import { datePart, employeeBody, nameRules, optionalEmailRule, phoneRule, salaryRule, type EditValues, type Employee } from './employee';

const editRules = {
  firstName: nameRules(pl.badFirstName),
  lastName: nameRules(pl.badLastName),
  email: [optionalEmailRule],
  phoneNumber: [phoneRule],
  salary: [salaryRule],
};

interface Props {
  employee: Employee;
  onClose: () => void;
  onSaved: () => void;
}

export function EmployeeEditDialog({ employee, onClose, onSaved }: Props) {
  const initial: EditValues = {
    firstName: employee.firstName,
    lastName: employee.lastName,
    gender: employee.gender,
    dateOfBirth: datePart(employee.dateOfBirth),
    email: employee.email ?? '',
    phoneNumber: employee.phoneNumber ?? '',
    salary: String(employee.salary),
    comments: employee.comments ?? '',
  };

  const send = async (values: EditValues): Promise<Notice | null> => {
    await api('PUT', 'Employees', employeeBody(employee, values));
    onSaved();
    return null;
  };
  const form = useForm(initial, () => editRules, send);
  const field = (name: keyof EditValues & string) => fieldProps(form, name);

  return (
    <Dialog title={pl.editEmployeeTitle}>
      <form onSubmit={form.submit} noValidate>
        <TextField label={pl.firstName} {...field('firstName')} />
        <TextField label={pl.lastName} {...field('lastName')} />
        <GenderField value={form.values.gender} onChange={(value) => form.set('gender', value)} />
        <TextField label={pl.dateOfBirth} type="date" {...field('dateOfBirth')} />
        <TextField label={pl.email} type="email" {...field('email')} />
        <TextField label={pl.phoneNumber} {...field('phoneNumber')} />
        <TextField label={pl.salary} inputMode="decimal" {...field('salary')} />
        <CommentsField value={form.values.comments} onChange={(value) => form.set('comments', value)} />
        <NoticeBar notice={form.notice} />
        <div className="d-flex justify-content-end gap-2">
          <button type="button" className="btn btn-outline-secondary" data-testid="cancel" onClick={onClose}>
            {pl.cancel}
          </button>
          <button type="submit" className="btn btn-primary" data-testid="submit" disabled={form.busy}>
            {pl.save}
          </button>
        </div>
      </form>
    </Dialog>
  );
}

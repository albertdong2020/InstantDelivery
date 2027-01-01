// 快递员的资料：全部只读，只显示，不做编辑。数据来自 Employees/LoggedCourierData。
// 老界面里的父母名、住址 API 不返回，老程序里也是空的，所以这里不放。
import { useEffect, useState } from 'react';
import { api } from '../shared/api';
import { MessageError } from '../shared/Message';
import { showDate, type Employee } from './employee';
import { pl } from '../text/pl';

export function CourierProfilePage() {
  const [employee, setEmployee] = useState<Employee | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let current = true;
    api<Employee>('GET', 'Employees/LoggedCourierData')
      .then((loaded) => {
        if (current) {
          if (loaded === null) {
            setFailed(true);
          } else {
            setEmployee(loaded);
          }
        }
      })
      .catch(() => {
        if (current) {
          setFailed(true);
        }
      });
    return () => {
      current = false;
    };
  }, []);

  if (failed) {
    return <MessageError text={pl.loadFailed} />;
  }
  if (employee === null) {
    return null;
  }

  const gender = employee.gender === 'Male' ? pl.genderMale : employee.gender === 'Female' ? pl.genderFemale : '';
  const facts: { name: string; label: string; value: string }[] = [
    { name: 'firstName', label: pl.firstName, value: employee.firstName },
    { name: 'lastName', label: pl.lastName, value: employee.lastName },
    { name: 'dateOfBirth', label: pl.dateOfBirth, value: showDate(employee.dateOfBirth) },
    { name: 'phoneNumber', label: pl.phoneNumber, value: employee.phoneNumber ?? '' },
    { name: 'salary', label: pl.salary, value: String(employee.salary) },
    { name: 'hireDate', label: pl.hireDate, value: showDate(employee.hireDate) },
    { name: 'email', label: pl.email, value: employee.email ?? '' },
    { name: 'pesel', label: pl.pesel, value: employee.pesel ?? '' },
    { name: 'gender', label: pl.gender, value: gender },
    { name: 'comments', label: pl.comments, value: employee.comments ?? '' },
  ];

  return (
    <section>
      <h4 className="mb-3">{pl.menuProfile}</h4>
      <dl className="row">
        {facts.map(({ name, label, value }) => (
          <div className="col-sm-6" key={name}>
            <dt>{label}</dt>
            <dd data-testid={`value-${name}`}>{value}</dd>
          </div>
        ))}
      </dl>
    </section>
  );
}

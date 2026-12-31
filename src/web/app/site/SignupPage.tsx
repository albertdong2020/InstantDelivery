// 注册。失败时显示 API 回答里的 message（照老代码，可能是 System.String[]，不要替它改）。
import { useNavigate } from 'react-router';
import { api, messageOf } from '../shared/api';
import { AddressFields } from '../shared/AddressFields';
import { addressBody, blankAddress } from '../shared/address';
import { matches, minLength, orNull, required, same, type Rule } from '../shared/form';
import { NoticeBar } from '../shared/NoticeBar';
import { TextField } from '../shared/TextField';
import { fieldProps, useForm, type Notice } from '../shared/useForm';
import { pl } from '../text/pl';

const initialValues = {
  userName: '',
  firstName: '',
  lastName: '',
  email: '',
  phoneNumber: '',
  password: '',
  confirmPassword: '',
  dateOfBirth: '',
  gender: 'Male',
  ...blankAddress,
};
type Values = typeof initialValues;

const genders = [
  { value: 'Male', label: pl.genderMale },
  { value: 'Female', label: pl.genderFemale },
];

const rulesOf = (values: Values): Record<string, Rule[]> => ({
  userName: [required(pl.required)],
  firstName: [required(pl.required)],
  lastName: [required(pl.required)],
  email: [required(pl.required), matches(/^[^\s@]+@[^\s@]+\.[^\s@]+$/, pl.badEmail)],
  password: [required(pl.required), minLength(6, pl.passwordMin)],
  confirmPassword: [required(pl.required), same(values.password, pl.passwordsDiffer)],
});

export function SignupPage() {
  const navigate = useNavigate();

  const send = async (values: Values): Promise<Notice | null> => {
    try {
      await api('POST', 'Customers/Register', {
        userName: values.userName,
        firstName: values.firstName,
        lastName: values.lastName,
        email: values.email,
        phoneNumber: orNull(values.phoneNumber),
        password: values.password,
        confirmPassword: values.confirmPassword,
        gender: values.gender,
        dateOfBirth: orNull(values.dateOfBirth),
        address: addressBody(values),
      });
    } catch (error) {
      return { kind: 'error', text: messageOf(error) ?? pl.saveFailed };
    }
    navigate('/portal/account-created');
    return null;
  };

  const form = useForm(initialValues, rulesOf, send);
  return (
    <section className="container py-4">
      <div className="row justify-content-center">
        <div className="col-lg-8">
          <h3>{pl.signupTitle}</h3>
          <form onSubmit={form.submit} noValidate>
            <TextField {...fieldProps(form, 'userName')} label={pl.userName} />
            <TextField {...fieldProps(form, 'firstName')} label={pl.firstName} />
            <TextField {...fieldProps(form, 'lastName')} label={pl.lastName} />
            <TextField {...fieldProps(form, 'email')} label={pl.email} type="email" />
            <TextField {...fieldProps(form, 'phoneNumber')} label={pl.phoneNumber} />
            <TextField {...fieldProps(form, 'password')} label={pl.password} type="password" />
            <TextField {...fieldProps(form, 'confirmPassword')} label={pl.confirmPassword} type="password" />
            <TextField {...fieldProps(form, 'dateOfBirth')} label={pl.dateOfBirth} type="date" />
            <fieldset className="mb-3">
              <legend className="col-form-label pt-0">{pl.gender}</legend>
              {genders.map(({ value, label }) => (
                <div className="form-check form-check-inline" key={value}>
                  <input
                    className="form-check-input"
                    type="radio"
                    id={`field-gender-${value}`}
                    name="gender"
                    value={value}
                    data-testid={`field-gender-${value}`}
                    checked={form.values.gender === value}
                    onChange={() => form.set('gender', value)}
                  />
                  <label className="form-check-label" htmlFor={`field-gender-${value}`}>{label}</label>
                </div>
              ))}
            </fieldset>
            <AddressFields values={form.values} onChange={form.set} />
            <NoticeBar notice={form.notice} />
            <button type="submit" className="btn btn-primary w-100" data-testid="submit" disabled={form.busy}>
              {pl.signupSubmit}
            </button>
          </form>
        </div>
      </div>
    </section>
  );
}

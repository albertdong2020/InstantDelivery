// 地址的六个输入框。字段名和老界面一样，data-testid 是 field-street 这样的。
import { pl } from '../text/pl';
import type { AddressField } from './address';
import type { Errors } from './form';
import { TextField } from './TextField';

interface Props {
  values: Record<AddressField, string>;
  onChange: (name: AddressField, value: string) => void;
  /** 字段的校验提示（可选）：寄件、签约等表单要显示 error-<字段> */
  errors?: Errors;
}

const fields: { name: AddressField; label: string }[] = [
  { name: 'street', label: pl.street },
  { name: 'number', label: pl.number },
  { name: 'postalCode', label: pl.postalCode },
  { name: 'city', label: pl.city },
  { name: 'state', label: pl.state },
  { name: 'country', label: pl.country },
];

export function AddressFields({ values, onChange, errors }: Props) {
  return (
    <>
      {fields.map(({ name, label }) => (
        <TextField
          key={name}
          name={name}
          label={label}
          value={values[name]}
          onChange={(value) => onChange(name, value)}
          error={errors?.[name]}
        />
      ))}
    </>
  );
}

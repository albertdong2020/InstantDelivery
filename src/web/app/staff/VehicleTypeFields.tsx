// 车的型号字段：马克、型号、载重、三个尺寸。编辑车和添加新型号共用。
import { TextField } from '../shared/TextField';
import type { Errors } from '../shared/form';
import { pl } from '../text/pl';
import type { TypeValues } from './vehicle';

type Name = keyof TypeValues & string;

interface Props {
  values: TypeValues;
  errors: Errors;
  onChange: (name: Name, value: string) => void;
}

export function VehicleTypeFields({ values, errors, onChange }: Props) {
  const field = (name: Name, label: string, inputMode?: 'decimal' | 'numeric') => (
    <TextField
      name={name}
      label={label}
      value={values[name]}
      onChange={(value) => onChange(name, value)}
      error={errors[name]}
      inputMode={inputMode}
    />
  );
  return (
    <>
      {field('brand', pl.vehBrand)}
      {field('model', pl.vehModel)}
      {field('payload', pl.vehPayload, 'numeric')}
      {field('availableSpaceX', pl.vehDimX, 'decimal')}
      {field('availableSpaceY', pl.vehDimY, 'decimal')}
      {field('availableSpaceZ', pl.vehDimZ, 'decimal')}
    </>
  );
}

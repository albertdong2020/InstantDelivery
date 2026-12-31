import { useState, type FormEvent } from 'react';
import { api } from '../shared/api';
import { MessageError } from '../shared/Message';
import { TextField } from '../shared/TextField';
import { between, matches, required, validate, type Errors, type Rule } from '../shared/form';
import { pl } from '../text/pl';

type Values = { weight: string; length: string; width: string; height: string };

// 与老的 PackageCostModel 特性一致：必填、只认数字（小数点）、范围
const numeric = matches(/^\d+(\.\d+)?$/, pl.notANumber);
const rules: Record<keyof Values, Rule[]> = {
  weight: [required(pl.required), numeric, between(1, 150, pl.weightRange)],
  length: [required(pl.required), numeric, between(1, 250, pl.lengthRange)],
  width: [required(pl.required), numeric, between(1, 100, pl.widthRange)],
  height: [required(pl.required), numeric, between(1, 100, pl.heightRange)],
};

const fields: { name: keyof Values; label: string }[] = [
  { name: 'weight', label: pl.weightLabel },
  { name: 'length', label: pl.lengthLabel },
  { name: 'width', label: pl.widthLabel },
  { name: 'height', label: pl.heightLabel },
];

export function CostPage() {
  const [values, setValues] = useState<Values>({ weight: '', length: '', width: '', height: '' });
  const [errors, setErrors] = useState<Errors>({});
  const [cost, setCost] = useState<number | null>(null);
  const [failed, setFailed] = useState(false);
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setCost(null);
    setFailed(false);
    const found = validate(values, rules);
    setErrors(found);
    if (Object.keys(found).length > 0) {
      return;
    }
    const query = new URLSearchParams({
      Weight: values.weight,
      Length: values.length,
      Width: values.width,
      Height: values.height,
    });
    setBusy(true);
    try {
      const result = await api<number>('GET', `Packages/Cost?${query.toString()}`);
      if (result === null) {
        setFailed(true);
      } else {
        setCost(result);
      }
    } catch {
      setFailed(true);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="container py-4">
      <h2>{pl.costPageTitle}</h2>
      <div className="row justify-content-center">
        <div className="col-lg-6">
          <form onSubmit={submit} noValidate>
            {fields.map(({ name, label }) => (
              <TextField
                key={name}
                name={name}
                label={label}
                inputMode="decimal"
                value={values[name]}
                onChange={(value) => setValues((previous) => ({ ...previous, [name]: value }))}
                error={errors[name]}
              />
            ))}
            <button type="submit" className="btn btn-primary" data-testid="submit" disabled={busy}>
              {pl.calculate}
            </button>
          </form>

          {failed && <div className="mt-3"><MessageError text={pl.costFailed} /></div>}
          {cost !== null && (
            <p className="mt-3">
              {pl.costPrefix}
              <span data-testid="cost-result">
                {cost.toLocaleString('pl-PL', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} {pl.currency}
              </span>
            </p>
          )}
        </div>
      </div>
    </section>
  );
}

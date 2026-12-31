import { useState } from 'react';
import { api } from '../shared/api';
import { between, matches, required, type Rule } from '../shared/form';
import { NoticeBar } from '../shared/NoticeBar';
import { TextField } from '../shared/TextField';
import { fieldProps, useForm, type Notice } from '../shared/useForm';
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

const costFailed: Notice = { kind: 'error', text: pl.costFailed };

export function CostPage() {
  const [cost, setCost] = useState<number | null>(null);

  const form = useForm<Values>({ weight: '', length: '', width: '', height: '' }, () => rules, async (values) => {
    setCost(null);
    const query = new URLSearchParams({
      Weight: values.weight,
      Length: values.length,
      Width: values.width,
      Height: values.height,
    });
    try {
      const result = await api<number>('GET', `Packages/Cost?${query.toString()}`);
      if (result === null) {
        return costFailed;
      }
      setCost(result);
      return null;
    } catch {
      return costFailed;
    }
  });

  return (
    <section className="container py-4">
      <h2>{pl.costPageTitle}</h2>
      <div className="row justify-content-center">
        <div className="col-lg-6">
          <form onSubmit={form.submit} noValidate>
            {fields.map(({ name, label }) => (
              <TextField key={name} {...fieldProps(form, name)} label={label} inputMode="decimal" />
            ))}
            <button type="submit" className="btn btn-primary" data-testid="submit" disabled={form.busy}>
              {pl.calculate}
            </button>
          </form>

          <div className="mt-3">
            <NoticeBar notice={form.notice} />
          </div>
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

// 寄件第 2 步：尺寸和重量。“下一步”先问 Packages/Cost，拿到运费才进第 3 步。
import { useEffect } from 'react';
import { Navigate, useNavigate } from 'react-router';
import { api } from '../../shared/api';
import { between, matches, required, type Rule } from '../../shared/form';
import { NoticeBar } from '../../shared/NoticeBar';
import { TextField } from '../../shared/TextField';
import { fieldProps, useForm, type Notice } from '../../shared/useForm';
import { pl } from '../../text/pl';
import { useSend, type Size } from './SendContext';
import { recipientDone, sizeRules } from './sendRules';

const fields: { name: keyof Size; label: string }[] = [
  { name: 'length', label: pl.lengthLabel },
  { name: 'height', label: pl.heightLabel },
  { name: 'width', label: pl.widthLabel },
  { name: 'weight', label: pl.weightLabel },
];

const costFailed: Notice = { kind: 'error', text: pl.costFailed };

function costQuery(size: Size): string {
  return new URLSearchParams({
    Weight: size.weight,
    Length: size.length,
    Width: size.width,
    Height: size.height,
  }).toString();
}

export function DimensionsStep() {
  const { state, saveSize, saveCost } = useSend();
  const navigate = useNavigate();
  const form = useForm<Size>(state.size, () => sizeRules, async (values) => {
    let cost: number | null;
    try {
      cost = await api<number>('GET', `Packages/Cost?${costQuery(values)}`);
    } catch {
      return costFailed;
    }
    if (cost === null) {
      return costFailed;
    }
    saveCost(values, cost);
    navigate('/portal/send/summary');
    return null;
  });

  useEffect(() => {
    saveSize(form.values);
  }, [form.values]);

  // 没做完第 1 步，不能来这里
  if (!recipientDone(state.recipient)) {
    return <Navigate to="/portal/send/address" replace />;
  }

  return (
    <form onSubmit={form.submit} noValidate className="col-lg-6">
      {fields.map(({ name, label }) => (
        <TextField key={name} {...fieldProps(form, name)} label={label} inputMode="decimal" />
      ))}
      <button type="submit" className="btn btn-primary" data-testid="submit" disabled={form.busy}>
        {pl.next}
      </button>
      <div className="mt-3">
        <NoticeBar notice={form.notice} />
      </div>
    </form>
  );
}

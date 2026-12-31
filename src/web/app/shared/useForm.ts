// 表单的状态：输入值、字段错误、整张表单的提示、提交中。点提交时先校验，合格才调 send。
import { useState, type FormEvent } from 'react';
import { pl } from '../text/pl';
import { validate, type Errors, type Rule } from './form';

export interface Notice {
  kind: 'error' | 'success';
  text: string;
}

export interface Form<V> {
  values: V;
  set: (name: keyof V & string, value: string) => void;
  errors: Errors;
  notice: Notice | null;
  busy: boolean;
  submit: (event: FormEvent<HTMLFormElement>) => void;
}

/**
 * send 返回要显示的提示（null 表示不用显示）。send 抛出的异常显示通用的出错提示。
 * 提交中按钮禁用，防止点两次。
 */
export function useForm<V extends Record<string, string>>(
  initial: V,
  rulesOf: (values: V) => Record<string, Rule[]>,
  send: (values: V) => Promise<Notice | null>,
): Form<V> {
  const [values, setValues] = useState<V>(initial);
  const [errors, setErrors] = useState<Errors>({});
  const [notice, setNotice] = useState<Notice | null>(null);
  const [busy, setBusy] = useState(false);

  function set(name: keyof V & string, value: string) {
    setValues((previous) => ({ ...previous, [name]: value }));
  }

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setNotice(null);
    const found = validate(values, rulesOf(values));
    setErrors(found);
    if (Object.keys(found).length > 0) {
      return;
    }
    setBusy(true);
    send(values)
      .catch((): Notice => ({ kind: 'error', text: pl.saveFailed }))
      .then((result) => setNotice(result))
      .finally(() => setBusy(false));
  }

  return { values, set, errors, notice, busy, submit };
}

/** 输入框要的属性，用 {...fieldProps(form, 'name')} 展开 */
export function fieldProps<V extends Record<string, string>>(form: Form<V>, name: keyof V & string) {
  return {
    name,
    value: form.values[name],
    onChange: (value: string) => form.set(name, value),
    error: form.errors[name],
  };
}

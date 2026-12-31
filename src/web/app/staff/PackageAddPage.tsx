// 添加包裹：四个尺寸必填，地址六项选填。四个尺寸都合格时自动问 Packages/Cost 显示价格；不合格时清空。
// 成功后回到包裹列表；取消回到员工门户首页。
import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router';
import { api } from '../shared/api';
import { AddressFields } from '../shared/AddressFields';
import { addressBody, blankAddress, type Address } from '../shared/address';
import { MessageError } from '../shared/Message';
import { NoticeBar } from '../shared/NoticeBar';
import { between, matches, required, type Rule } from '../shared/form';
import { fieldProps, useForm, type Notice } from '../shared/useForm';
import { TextField } from '../shared/TextField';
import { pl } from '../text/pl';
import { money } from './package';

type Dimension = 'weight' | 'height' | 'width' | 'length';
const dimensions: Dimension[] = ['weight', 'height', 'width', 'length'];

type AddValues = Record<Dimension, string> & Address;

const NUMBER = /^[0-9]+(\.[0-9]+)?$/;

const dimensionRules = (min: number, max: number, message: string): Rule[] => [
  required(pl.required),
  matches(NUMBER, pl.notANumber),
  between(min, max, message),
];

const addRules: Record<keyof AddValues, Rule[]> = {
  weight: dimensionRules(1, 150, pl.weightRange),
  height: dimensionRules(1, 100, pl.heightRange),
  width: dimensionRules(1, 100, pl.widthRange),
  length: dimensionRules(1, 250, pl.lengthRange),
  street: [],
  number: [],
  postalCode: [],
  city: [],
  state: [],
  country: [],
};

const emptyValues: AddValues = { weight: '', height: '', width: '', length: '', ...blankAddress };

/** 一个尺寸是否合格：和校验用同一套规则 */
const fits = (name: Dimension, values: AddValues): boolean => addRules[name].every((rule) => rule.ok(values[name]));

export function PackageAddPage() {
  const navigate = useNavigate();
  const send = async (values: AddValues): Promise<Notice | null> => {
    await api('POST', 'Packages/Register', {
      weight: Number(values.weight),
      height: Number(values.height),
      width: Number(values.width),
      length: Number(values.length),
      cost: 0,
      status: 'InWarehouse',
      employeeId: null,
      sender: null,
      recipient: null,
      shippingAddress: addressBody(values),
    });
    navigate('/staff/packages');
    return null;
  };
  const form = useForm(emptyValues, () => addRules, send);
  const field = (name: keyof AddValues & string) => fieldProps(form, name);

  // 四个尺寸都合格才问价格；查询串变了，旧的回答作废
  const { values } = form;
  const ready = dimensions.every((name) => fits(name, values));
  const query = ready
    ? new URLSearchParams({ Weight: values.weight, Height: values.height, Width: values.width, Length: values.length }).toString()
    : null;
  const [cost, setCost] = useState<number | null>(null);
  const [costFailed, setCostFailed] = useState(false);
  useEffect(() => {
    if (query === null) {
      setCost(null);
      setCostFailed(false);
      return;
    }
    let current = true;
    setCostFailed(false);
    api<number>('GET', `Packages/Cost?${query}`)
      .then((value) => {
        if (current) {
          setCost(value);
        }
      })
      .catch(() => {
        if (current) {
          setCost(null);
          setCostFailed(true);
        }
      });
    return () => {
      current = false;
    };
  }, [query]);

  return (
    <section>
      <h4 className="mb-3">{pl.menuPackagesNew}</h4>
      <form onSubmit={form.submit} noValidate>
        <div className="row">
          <div className="col-md-6">
            <TextField label={pl.weightLabel} inputMode="decimal" {...field('weight')} />
            <TextField label={pl.heightLabel} inputMode="decimal" {...field('height')} />
            <TextField label={pl.widthLabel} inputMode="decimal" {...field('width')} />
            <TextField label={pl.lengthLabel} inputMode="decimal" {...field('length')} />
            <div className="mb-3">
              <span className="form-label d-block">{pl.pkCost}</span>
              {/* 浏览器翻译会把 18.00 当成时间，变成 6:00 PM */}
              <span data-testid="cost" translate="no">{cost === null ? '' : money(cost)}</span>
            </div>
            {costFailed && <MessageError text={pl.costFailed} />}
          </div>
          <div className="col-md-6">
            <h6>{pl.pkAddress}</h6>
            <AddressFields
              values={form.values}
              onChange={(name, value) => form.set(name, value)}
            />
          </div>
        </div>
        <NoticeBar notice={form.notice} />
        <div className="d-flex gap-2">
          <button type="submit" className="btn btn-primary" data-testid="submit" disabled={form.busy}>
            {pl.save}
          </button>
          <button type="button" className="btn btn-outline-secondary" data-testid="cancel" onClick={() => navigate('/staff')}>
            {pl.cancel}
          </button>
        </div>
      </form>
    </section>
  );
}

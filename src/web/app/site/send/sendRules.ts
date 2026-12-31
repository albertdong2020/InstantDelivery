// 寄件的校验：和 PackageDto 的特性一致（必填、只认数字（小数点）、范围）。收件人的选填项是 state。
import { between, matches, required, validate, type Rule } from '../../shared/form';
import { pl } from '../../text/pl';
import type { Recipient, Size } from './SendContext';

const numeric = matches(/^\d+(\.\d+)?$/, pl.notANumber);

export const recipientRules: Record<keyof Recipient, Rule[]> = {
  recipient: [required(pl.required)],
  street: [required(pl.required)],
  number: [required(pl.required)],
  postalCode: [required(pl.required)],
  city: [required(pl.required)],
  state: [],
  country: [required(pl.required)],
};

export const sizeRules: Record<keyof Size, Rule[]> = {
  length: [required(pl.required), numeric, between(1, 250, pl.lengthRange)],
  width: [required(pl.required), numeric, between(1, 100, pl.widthRange)],
  height: [required(pl.required), numeric, between(1, 100, pl.heightRange)],
  weight: [required(pl.required), numeric, between(1, 150, pl.weightRange)],
};

/** 第 1 步是否填完（用来决定能不能打开第 2 步） */
export const recipientDone = (recipient: Recipient): boolean => Object.keys(validate(recipient, recipientRules)).length === 0;

/** 第 2 步是否填完 */
export const sizeDone = (size: Size): boolean => Object.keys(validate(size, sizeRules)).length === 0;

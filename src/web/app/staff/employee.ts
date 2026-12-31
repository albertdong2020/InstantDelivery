// 员工的数据形状、校验规则、日期和发给 API 的正文。
// 名字的规则和 DTO 一样（首字母大写，其余小写，可以有波兰字母），但要整串匹配：老的正则没有锚定，“aZenon”也能过。
// 正则里的波兰字母写成转义，因为 .ts 文件里不许直接出现波兰字母（见 docs/前端约定.md 第 2 节）。
import { matches, orNull, required, type Rule } from '../shared/form';
import { pl } from '../text/pl';

export interface Employee {
  id: number;
  firstName: string;
  lastName: string;
  gender: string;
  dateOfBirth: string | null;
  phoneNumber: string | null;
  email: string | null;
  pesel: string | null;
  comments: string | null;
  salary: number;
  hireDate: string | null;
  role: string | null;
}

const UPPER = '\u0104\u0106\u0118\u0141\u0143\u00D3\u015A\u0179\u017B';
const LOWER = '\u0105\u0107\u0119\u0142\u0144\u00F3\u015B\u017A\u017C';
const NAME = new RegExp(`^[A-Z${UPPER}][a-z${LOWER}]*$`);
const MIDDLE_NAME = new RegExp(`^[A-Z${UPPER}][a-z${LOWER}]+$`);
const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const PHONE = /^\+?[0-9][0-9 ()-]{5,}$/;
const NUMBER = /^[0-9]+(\.[0-9]+)?$/;

/** 选填：没填时不查，填了才查 */
export const optional = (rule: Rule): Rule => ({
  message: rule.message,
  ok: (value) => value.trim() === '' || rule.ok(value),
});

export const nameRules = (message: string): Rule[] => [required(pl.required), matches(NAME, message)];
export const middleNameRule = optional(matches(MIDDLE_NAME, pl.badFirstName));
export const emailRules: Rule[] = [required(pl.required), matches(EMAIL, pl.badEmail)];
export const optionalEmailRule = optional(matches(EMAIL, pl.badEmail));
export const phoneRule = optional(matches(PHONE, pl.badPhone));
export const salaryRule = optional(matches(NUMBER, pl.notANumber));

/** API 给的日期是 1990-05-17T00:00:00；取前 10 个字符，不经过 Date（会差一天） */
export const datePart = (iso: string | null): string => (iso ?? '').slice(0, 10);

/** 列表里显示的日期：dd/MM/yyyy，和老界面一样 */
export function showDate(iso: string | null): string {
  const day = datePart(iso);
  return day === '' ? '' : `${day.slice(8, 10)}/${day.slice(5, 7)}/${day.slice(0, 4)}`;
}

/** 工资：没填当 0；只认小数点 */
export const salaryOf = (text: string): number => (text.trim() === '' ? 0 : Number(text));

export type EditValues = {
  firstName: string;
  lastName: string;
  gender: string;
  dateOfBirth: string;
  email: string;
  phoneNumber: string;
  salary: string;
  comments: string;
};

/**
 * PUT 会替换整个员工，所以弹窗里没有的字段（PESEL、入职日期、角色）原样送回。
 * 邮箱在弹窗里可以改，留空传 null。日期没改过就送回原来的字符串。
 */
export function employeeBody(original: Employee, values: EditValues) {
  const sameDate = datePart(values.dateOfBirth) === datePart(original.dateOfBirth);
  return {
    id: original.id,
    role: original.role,
    email: orNull(values.email),
    pesel: original.pesel,
    hireDate: original.hireDate,
    firstName: values.firstName,
    lastName: values.lastName,
    gender: values.gender,
    dateOfBirth: sameDate ? original.dateOfBirth : orNull(values.dateOfBirth),
    phoneNumber: orNull(values.phoneNumber),
    salary: salaryOf(values.salary),
    comments: orNull(values.comments),
  };
}

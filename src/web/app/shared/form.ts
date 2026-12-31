// 表单校验：点提交时调用 validate，返回每个字段第一条不通过的提示。

export interface Rule {
  message: string;
  ok: (value: string) => boolean;
}

export type Errors = Partial<Record<string, string>>;

export const required = (message: string): Rule => ({
  message,
  ok: (value) => value.trim() !== '',
});

export const matches = (pattern: RegExp, message: string): Rule => ({
  message,
  ok: (value) => pattern.test(value),
});

export const between = (min: number, max: number, message: string): Rule => ({
  message,
  ok: (value) => {
    const number = Number(value);
    return number >= min && number <= max;
  },
});

/** 规则按顺序查，每个字段只报第一条不通过的 */
export function validate(values: Record<string, string>, rules: Record<string, Rule[]>): Errors {
  const errors: Errors = {};
  for (const [field, list] of Object.entries(rules)) {
    const failed = list.find((rule) => !rule.ok(values[field]));
    if (failed) {
      errors[field] = failed.message;
    }
  }
  return errors;
}

// 员工表单里两个不是单行输入框的字段：性别（两个单选）和备注（多行）。
import { pl } from '../text/pl';

const genders: [string, string][] = [['Male', pl.genderMale], ['Female', pl.genderFemale]];

interface GenderProps {
  value: string;
  onChange: (value: string) => void;
}

export function GenderField({ value, onChange }: GenderProps) {
  return (
    <fieldset className="mb-3">
      <legend className="form-label fs-6">{pl.gender}</legend>
      {genders.map(([code, text]) => (
        <div className="form-check form-check-inline" key={code}>
          <input
            className="form-check-input"
            type="radio"
            name="gender"
            id={`field-gender-${code}`}
            data-testid={`field-gender-${code}`}
            value={code}
            checked={value === code}
            onChange={() => onChange(code)}
          />
          <label className="form-check-label" htmlFor={`field-gender-${code}`}>{text}</label>
        </div>
      ))}
    </fieldset>
  );
}

interface CommentsProps {
  value: string;
  onChange: (value: string) => void;
}

export function CommentsField({ value, onChange }: CommentsProps) {
  return (
    <div className="mb-3">
      <label htmlFor="field-comments" className="form-label">{pl.comments}</label>
      <textarea
        id="field-comments"
        name="comments"
        data-testid="field-comments"
        className="form-control"
        rows={3}
        value={value}
        onChange={(event) => onChange(event.target.value)}
      />
    </div>
  );
}

// 带 <label> 的输入框。data-testid 是 field-<name>，错误提示是 error-<name>（没有错时不渲染）。

interface Props {
  name: string;
  label: string;
  value: string;
  onChange: (value: string) => void;
  error?: string;
  type?: string;
  inputMode?: 'decimal' | 'numeric';
  placeholder?: string;
}

export function TextField({ name, label, value, onChange, error, type = 'text', inputMode, placeholder }: Props) {
  const id = `field-${name}`;
  return (
    <div className="mb-3">
      <label htmlFor={id} className="form-label">{label}</label>
      <input
        id={id}
        name={name}
        data-testid={id}
        type={type}
        inputMode={inputMode}
        placeholder={placeholder}
        value={value}
        onChange={(event) => onChange(event.target.value)}
        className={error ? 'form-control is-invalid' : 'form-control'}
        aria-invalid={error ? true : undefined}
      />
      {error && <div className="invalid-feedback d-block" data-testid={`error-${name}`}>{error}</div>}
    </div>
  );
}

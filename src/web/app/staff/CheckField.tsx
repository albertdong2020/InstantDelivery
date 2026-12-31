// 勾选框：带 <label>，data-testid 是 field-<name>。
interface Props {
  name: string;
  label: string;
  checked: boolean;
  onChange: (checked: boolean) => void;
}

export function CheckField({ name, label, checked, onChange }: Props) {
  const id = `field-${name}`;
  return (
    <div className="form-check mb-3">
      <input
        id={id}
        name={name}
        data-testid={id}
        type="checkbox"
        className="form-check-input"
        checked={checked}
        onChange={(event) => onChange(event.target.checked)}
      />
      <label htmlFor={id} className="form-check-label">{label}</label>
    </div>
  );
}

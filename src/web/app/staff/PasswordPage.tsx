// 修改密码：表单和共用的一样。取消就是清空表单和提示（换一个新的表单实例）。
import { useState } from 'react';
import { PasswordForm } from '../shared/PasswordForm';
import { pl } from '../text/pl';

export function PasswordPage() {
  const [generation, setGeneration] = useState(0);
  return (
    <section style={{ maxWidth: '32rem' }}>
      <PasswordForm key={generation} />
      <button type="button" className="btn btn-outline-secondary" data-testid="cancel" onClick={() => setGeneration(generation + 1)}>
        {pl.cancel}
      </button>
    </section>
  );
}

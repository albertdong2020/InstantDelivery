// 三步的进度条：走过的步骤标成完成，当前步骤高亮。
import { useLocation } from 'react-router';
import { pl } from '../../text/pl';

const steps = [
  { path: 'address', label: pl.stepAddress },
  { path: 'dimensions', label: pl.stepDimensions },
  { path: 'summary', label: pl.stepSummary },
];

export function SendSteps() {
  const { pathname } = useLocation();
  const active = Math.max(0, steps.findIndex((step) => pathname.endsWith(`/${step.path}`)));
  return (
    <ol className="send-steps" aria-label={pl.sendTitle}>
      {steps.map((step, index) => {
        const state = index < active ? 'done' : index === active ? 'current' : '';
        return (
          <li key={step.path} className={state} aria-current={index === active ? 'step' : undefined}>
            <span className="send-dot">{index + 1}</span>
            <div>{step.label}</div>
          </li>
        );
      })}
    </ol>
  );
}

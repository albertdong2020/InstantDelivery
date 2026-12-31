// 寄件的外壳：标题、三步的进度条，和当前步骤。状态放在这一层，三步之间切换时不丢。
import { Outlet } from 'react-router';
import { pl } from '../../text/pl';
import { SendProvider } from './SendContext';
import { SendSteps } from './SendSteps';
import './sendSteps.css';

export function SendLayout() {
  return (
    <SendProvider>
      <section>
        <h2>{pl.sendTitle}</h2>
        <SendSteps />
        <Outlet />
      </section>
    </SendProvider>
  );
}

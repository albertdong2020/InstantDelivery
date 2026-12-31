// 员工门户首页：只有一句说明，功能都在左边的菜单里。
import { pl } from '../text/pl';

export function HomePage() {
  return (
    <section>
      <h4>{pl.staffHomeTitle}</h4>
      <p>{pl.staffHomeText}</p>
    </section>
  );
}

// 财务统计：环形图，下面是每一项的数字。
import { Cell, Legend, Pie, PieChart, ResponsiveContainer, Tooltip } from 'recharts';
import { MessageError } from '../shared/Message';
import { pl } from '../text/pl';
import { StatNumbers } from './StatNumbers';
import { useStatistics } from './useStatistics';

interface Finance {
  totalPackagesValue: number;
  totalEmployeesSalaries: number;
  totalTaxes: number;
}

const colors = ['#0d6efd', '#198754', '#dc3545', '#ffc107', '#6f42c1', '#20c997'];

export function FinancePage() {
  const { data, failed } = useStatistics<Finance>('Statistics/Finance');
  if (failed) {
    return <MessageError text={pl.loadFailed} />;
  }
  if (data === null) {
    return <p>{pl.loading}</p>;
  }
  const names = pl.pkFinanceNames;
  const items = (Object.keys(names) as (keyof Finance)[]).map((key) => ({ key, label: names[key], value: data[key] }));
  return (
    <section>
      <h4 className="mb-3">{pl.menuStatisticsFinance}</h4>
      <ResponsiveContainer width="100%" height={320}>
        <PieChart>
          <Pie data={items.map(({ label, value }) => ({ name: label, value }))} dataKey="value" nameKey="name" innerRadius={70} outerRadius={120}>
            {items.map(({ key }, index) => (
              <Cell key={key} fill={colors[index % colors.length]} />
            ))}
          </Pie>
          <Tooltip />
          <Legend />
        </PieChart>
      </ResponsiveContainer>
      <StatNumbers items={items} />
    </section>
  );
}

// 数量统计：条形图，下面是每一项的数字。
import { Bar, BarChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { MessageError } from '../shared/Message';
import { pl } from '../text/pl';
import { StatNumbers } from './StatNumbers';
import { useStatistics } from './useStatistics';

interface General {
  employeesCount: number;
  allVehiclesCount: number;
  usedVehicles: number;
  unusedVehicles: number;
  allPackagesCount: number;
  assignedPackages: number;
  unassignedPackages: number;
}

export function GeneralPage() {
  const { data, failed } = useStatistics<General>('Statistics/General');
  if (failed) {
    return <MessageError text={pl.loadFailed} />;
  }
  if (data === null) {
    return <p>{pl.loading}</p>;
  }
  const names = pl.pkGeneralNames;
  const items = (Object.keys(names) as (keyof General)[]).map((key) => ({ key, label: names[key], value: data[key] }));
  return (
    <section>
      <h4 className="mb-3">{pl.menuStatisticsGeneral}</h4>
      <ResponsiveContainer width="100%" height={360}>
        <BarChart data={items.map(({ label, value }) => ({ name: label, value }))} layout="vertical" margin={{ top: 10, right: 30, bottom: 5, left: 10 }}>
          <XAxis type="number" allowDecimals={false} />
          <YAxis type="category" dataKey="name" width={180} />
          <Tooltip />
          <Bar dataKey="value" fill="#0d6efd" />
        </BarChart>
      </ResponsiveContainer>
      <StatNumbers items={items} />
    </section>
  );
}

// 一张折线图，下面一行数字。数字只放数字（data-testid 是 stat-…），取整。
import { CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { pl } from '../text/pl';

export interface Point {
  testid: string;
  label: string;
  count: number;
}

export function StatChart({ points }: { points: Point[] }) {
  const data = points.map(({ label, count }) => ({ label, count }));
  return (
    <>
      <ResponsiveContainer width="100%" height={300}>
        <LineChart data={data} margin={{ top: 10, right: 20, bottom: 5, left: 0 }}>
          <CartesianGrid strokeDasharray="3 3" />
          <XAxis dataKey="label" />
          <YAxis allowDecimals={false} />
          <Tooltip />
          <Line type="monotone" dataKey="count" name={pl.packagesSeries} stroke="#0d6efd" />
        </LineChart>
      </ResponsiveContainer>
      <ul className="list-unstyled d-flex flex-nowrap overflow-auto gap-2 mt-2 small">
        {points.map((point) => (
          <li key={point.testid} className="flex-shrink-0 text-center px-1">
            <div>{point.label}</div>
            <div data-testid={point.testid}>{Math.round(point.count)}</div>
          </li>
        ))}
      </ul>
    </>
  );
}

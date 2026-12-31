// 统计：本周每天、今年每月的寄件数量。没有数据的天和月是 0；星期一放在最前。
import { useEffect, useState } from 'react';
import { api } from '../shared/api';
import { MessageError } from '../shared/Message';
import { pl } from '../text/pl';
import { StatChart, type Point } from './StatChart';

interface Statistics {
  weekStatistics: { day: number; count: number }[];
  monthStatistics: { month: number; count: number }[];
}

// day：0 是星期日，1–6 是星期一到六；month：1 到 12
const weekOrder = [1, 2, 3, 4, 5, 6, 0];
const monthOrder = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];

export function StatisticsPage() {
  const [stats, setStats] = useState<Statistics | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let current = true;
    api<Statistics>('GET', 'Customers/Packages/Statistics')
      .then((loaded) => {
        if (!current) {
          return;
        }
        if (loaded === null) {
          setFailed(true);
        } else {
          setStats(loaded);
        }
      })
      .catch(() => {
        if (current) {
          setFailed(true);
        }
      });
    return () => {
      current = false;
    };
  }, []);

  if (failed) {
    return <div className="py-4"><MessageError text={pl.loadFailed} /></div>;
  }
  if (stats === null) {
    return <p className="py-4">{pl.loading}</p>;
  }

  const week: Point[] = weekOrder.map((day) => ({
    testid: `stat-day-${day}`,
    label: pl.weekDays[day],
    count: stats.weekStatistics.find((s) => s.day === day)?.count ?? 0,
  }));
  const month: Point[] = monthOrder.map((m) => ({
    testid: `stat-month-${m}`,
    label: pl.months[m - 1],
    count: stats.monthStatistics.find((s) => s.month === m)?.count ?? 0,
  }));

  return (
    <section>
      <h2>{pl.statisticsTitle}</h2>
      <div className="row mt-4">
        <div className="col-xl-6 mb-4">
          <h3 className="h5">{pl.thisWeek}</h3>
          <StatChart points={week} />
        </div>
        <div className="col-xl-6 mb-4">
          <h3 className="h5">{pl.thisYear}</h3>
          <StatChart points={month} />
        </div>
      </div>
    </section>
  );
}

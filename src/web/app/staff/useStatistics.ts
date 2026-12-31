// 统计的数据：读一次，失败或没有正文时 failed 为真。旧的回答晚到时不盖掉新的（见 shared/usePage.ts）。
import { useEffect, useState } from 'react';
import { api } from '../shared/api';

export interface StatisticsState<T> {
  data: T | null;
  failed: boolean;
}

export function useStatistics<T>(path: string): StatisticsState<T> {
  const [state, setState] = useState<StatisticsState<T>>({ data: null, failed: false });
  useEffect(() => {
    let current = true;
    api<T>('GET', path)
      .then((loaded) => {
        if (current) {
          setState({ data: loaded, failed: loaded === null });
        }
      })
      .catch(() => {
        if (current) {
          setState({ data: null, failed: true });
        }
      });
    return () => {
      current = false;
    };
  }, [path]);
  return state;
}

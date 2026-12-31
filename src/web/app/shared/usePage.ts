// 读一页的数据：页码、每页条数、筛选、排序。改任何一项都回到第 1 页。
// 筛选边输入边查，停顿约 300 毫秒才发请求。旧请求的回答晚到时不盖掉新的：每次 effect 重跑时，上一次的回答都作废。
import { useEffect, useState } from 'react';
import { api } from './api';

export type SortDirection = 'Ascending' | 'Descending';

export interface PageOptions {
  pageSize: number;
  /** 筛选：键就是 API 的参数名（例如 lastName），空的不发 */
  filters?: Record<string, string>;
  /** 排序：property 是 API 的 SortProperty（首字母大写），不排序就不传 */
  sort?: { property: string; direction: SortDirection };
  /** 改了数据以后要重新读当前页：改这个数字（不改查询，页码不变） */
  version?: number;
}

export interface PageAnswer<T> {
  pageCollection: T[];
  pageCount: number;
}

export interface Page<T> {
  rows: T[];
  failed: boolean;
  pageIndex: number;
  pageCount: number;
  setPageIndex: (index: number) => void;
}

interface Query {
  pageSize: number;
  filters: Record<string, string>;
  sort: { property: string; direction: SortDirection } | null;
}

const FILTER_DELAY_MS = 300;

/** path 不带前导斜杠，例如 `Customers/Packages/Page`。页码从 1 开始。 */
export function usePage<T>(path: string, options: PageOptions): Page<T> {
  const version = options.version ?? 0;
  const filtersNow = JSON.stringify(options.filters ?? {});
  const [filtersApplied, setFiltersApplied] = useState(filtersNow);
  useEffect(() => {
    const timer = setTimeout(() => setFiltersApplied(filtersNow), FILTER_DELAY_MS);
    return () => clearTimeout(timer);
  }, [filtersNow]);

  const query = JSON.stringify({
    pageSize: options.pageSize,
    filters: JSON.parse(filtersApplied) as Record<string, string>,
    sort: options.sort ?? null,
  });

  // 记下是哪个查询的第几页；查询一变，页码自动回到 1
  const [nav, setNav] = useState({ query, index: 1 });
  // 查询变了就记成第 1 页（不能等回到原来的查询时还停在旧页码上）
  if (nav.query !== query) {
    setNav({ query, index: 1 });
  }
  const pageIndex = nav.query === query ? nav.index : 1;

  const [answer, setAnswer] = useState<PageAnswer<T> | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    const parsed = JSON.parse(query) as Query;
    const params = new URLSearchParams({ PageSize: String(parsed.pageSize), PageIndex: String(pageIndex) });
    if (parsed.sort) {
      params.set('SortProperty', parsed.sort.property);
      params.set('SortDirection', parsed.sort.direction);
    }
    for (const [name, value] of Object.entries(parsed.filters)) {
      if (value.trim() !== '') {
        params.set(name, value);
      }
    }
    let current = true;
    setFailed(false);
    api<PageAnswer<T>>('GET', `${path}?${params.toString()}`)
      .then((loaded) => {
        if (!current) {
          return;
        }
        if (loaded === null) {
          setFailed(true);
        } else {
          setAnswer(loaded);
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
  }, [path, query, pageIndex, version]);

  return {
    rows: answer?.pageCollection ?? [],
    failed,
    pageIndex,
    pageCount: Math.max(1, answer?.pageCount ?? 1),
    setPageIndex: (index: number) => setNav({ query, index }),
  };
}

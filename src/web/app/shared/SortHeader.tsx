// 可以点的表头：第一次点升序，再点倒过来；标题后面的箭头表示现在按这一列排。
import type { SortDirection } from './usePage';

export interface Sort {
  property: string;
  direction: SortDirection;
}

/** 点了 property 之后的排序：同一列就倒过来，换了列就从升序开始 */
export function nextSort(previous: Sort | undefined, property: string): Sort {
  if (previous?.property === property) {
    return { property, direction: previous.direction === 'Ascending' ? 'Descending' : 'Ascending' };
  }
  return { property, direction: 'Ascending' };
}

interface Props {
  property: string;
  label: string;
  sort: Sort | undefined;
  onSort: (property: string) => void;
}

export function SortHeader({ property, label, sort, onSort }: Props) {
  const arrow = sort?.property !== property ? '' : sort.direction === 'Ascending' ? ' ▲' : ' ▼';
  return (
    <th scope="col">
      <button
        type="button"
        className="btn btn-link p-0 text-decoration-none text-reset fw-bold"
        data-testid={`sort-${property}`}
        onClick={() => onSort(property)}
      >
        {label}{arrow}
      </button>
    </th>
  );
}

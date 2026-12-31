// 分页条：上一页、下一页、当前页、总页数；可选每页条数的下拉（page-size）。
// 第一页时上一页禁用，最后一页时下一页禁用。
import { pl } from '../text/pl';

interface Props {
  pageIndex: number;
  pageCount: number;
  onPageChange: (index: number) => void;
  /** 下面三项要一起给才显示每页条数的下拉 */
  pageSize?: number;
  pageSizes?: number[];
  onPageSizeChange?: (size: number) => void;
}

export function PageBar({ pageIndex, pageCount, onPageChange, pageSize, pageSizes, onPageSizeChange }: Props) {
  return (
    <nav className="d-flex flex-wrap align-items-center justify-content-between gap-2 mt-3" aria-label={pl.pagination}>
      <div className="btn-group">
        <button
          type="button"
          className="btn btn-outline-secondary"
          data-testid="page-prev"
          disabled={pageIndex <= 1}
          onClick={() => onPageChange(pageIndex - 1)}
        >
          {pl.pagePrev}
        </button>
        <button
          type="button"
          className="btn btn-outline-secondary"
          data-testid="page-next"
          disabled={pageIndex >= pageCount}
          onClick={() => onPageChange(pageIndex + 1)}
        >
          {pl.pageNext}
        </button>
      </div>
      <span>
        {pl.pageLabel} <span data-testid="page-current">{pageIndex}</span> {pl.pageOf}{' '}
        <span data-testid="page-count">{pageCount}</span>
      </span>
      {pageSize !== undefined && pageSizes && onPageSizeChange && (
        <div className="d-flex align-items-center gap-2">
          <label htmlFor="page-size">{pl.perPage}</label>
          <select
            id="page-size"
            name="page-size"
            className="form-select form-select-sm w-auto"
            data-testid="page-size"
            value={pageSize}
            onChange={(event) => onPageSizeChange(Number(event.target.value))}
          >
            {pageSizes.map((size) => (
              <option key={size} value={size}>{size}</option>
            ))}
          </select>
        </div>
      )}
    </nav>
  );
}

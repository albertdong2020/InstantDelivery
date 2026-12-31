// 员工经手包裹（只有快递员）：分页、排序、三个筛选。每行一个“展开”，展开后每个包裹一行（编号、重量、尺寸、地址）。
import { Fragment, useState } from 'react';
import { MessageError } from '../shared/Message';
import { PageBar } from '../shared/PageBar';
import { SortHeader, nextSort, type Sort } from '../shared/SortHeader';
import { usePage } from '../shared/usePage';
import { pl } from '../text/pl';
import { EmployeeFilters, filterParams, noFilters, type FilterValues } from './EmployeeFilters';
import type { AddressField } from '../shared/address';

interface PackageRow {
  id: number;
  weight: number;
  length: number;
  width: number;
  height: number;
  shippingAddress: Partial<Record<AddressField, string | null>> | null;
}

export interface CourierRow {
  id: number;
  firstName: string;
  lastName: string;
  packages: PackageRow[];
}

const pageSizes = [10, 20, 30, 40, 50, 100];

/** 地址在一行里：街道和门牌、邮编和城市、województwo、国家；没有的部分跳过 */
function addressText(address: PackageRow['shippingAddress']): string {
  const parts = [
    [address?.street, address?.number].filter(Boolean).join(' '),
    [address?.postalCode, address?.city].filter(Boolean).join(' '),
    address?.state,
    address?.country,
  ];
  return parts.filter((part) => part !== undefined && part !== null && part !== '').join(', ');
}

export function EmployeePackagesPage() {
  const [pageSize, setPageSize] = useState(30);
  const [sort, setSort] = useState<Sort | undefined>(undefined);
  const [filters, setFilters] = useState<FilterValues>(noFilters);
  const [open, setOpen] = useState<number[]>([]);
  const page = usePage<CourierRow>('Employees/Packages/Page', { pageSize, sort, filters: filterParams(filters) });

  const changeFilter = (name: keyof FilterValues, value: string) => setFilters((previous) => ({ ...previous, [name]: value }));
  const sortBy = (property: string) => setSort((previous) => nextSort(previous, property));
  const toggle = (id: number) => setOpen((previous) => (previous.includes(id) ? previous.filter((x) => x !== id) : [...previous, id]));

  return (
    <section>
      <h4 className="mb-3">{pl.menuEmployeesPackages}</h4>
      <EmployeeFilters values={filters} onChange={changeFilter} />
      {page.failed && <MessageError text={pl.loadFailed} />}
      <div className="table-responsive">
        <table className="table table-hover align-middle">
          <thead>
            <tr>
              <SortHeader property="FirstName" label={pl.firstName} sort={sort} onSort={sortBy} />
              <SortHeader property="LastName" label={pl.lastName} sort={sort} onSort={sortBy} />
              <th scope="col">{pl.packagesCount}</th>
              <th scope="col" />
            </tr>
          </thead>
          <tbody>
            {page.rows.map((courier) => {
              const expanded = open.includes(courier.id);
              return (
                <Fragment key={courier.id}>
                  <tr data-testid="row" data-id={courier.id}>
                    <td data-testid="cell-firstName">{courier.firstName}</td>
                    <td data-testid="cell-lastName">{courier.lastName}</td>
                    <td data-testid="cell-packagesCount">{courier.packages.length}</td>
                    <td className="text-end">
                      <button
                        type="button"
                        className="btn btn-sm btn-outline-primary"
                        data-testid="expand"
                        aria-expanded={expanded}
                        disabled={courier.packages.length === 0}
                        onClick={() => toggle(courier.id)}
                      >
                        {expanded ? pl.hidePackages : pl.showPackages}
                      </button>
                    </td>
                  </tr>
                  {expanded && courier.packages.map((item) => (
                    <tr key={item.id} data-testid="detail-row" className="table-light">
                      <td>{pl.colId} {item.id}</td>
                      <td>{item.weight} {pl.weightUnit}</td>
                      <td>{item.length} × {item.width} × {item.height} {pl.dimensionsUnit}</td>
                      <td>{addressText(item.shippingAddress)}</td>
                    </tr>
                  ))}
                </Fragment>
              );
            })}
          </tbody>
        </table>
      </div>
      <PageBar
        pageIndex={page.pageIndex}
        pageCount={page.pageCount}
        onPageChange={page.setPageIndex}
        pageSize={pageSize}
        pageSizes={pageSizes}
        onPageSizeChange={setPageSize}
      />
    </section>
  );
}

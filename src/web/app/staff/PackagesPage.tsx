// 包裹列表：编号、负责人、状态三个筛选，分页。每行一个“编辑”“删除”。
// 弹窗开着时，后面的分页条不渲染。
import { useState } from 'react';
import { MessageError } from '../shared/Message';
import { PageBar } from '../shared/PageBar';
import { usePage } from '../shared/usePage';
import { pl } from '../text/pl';
import { PackageDeleteDialog } from './PackageDeleteDialog';
import { PackageEditDialog } from './PackageEditDialog';
import { PackageFilterFields } from './PackageFilters';
import { noPackageFilters, packageFilterParams, money, type Package, type PackageFilters } from './package';

const pageSizes = [10, 20, 30, 40, 50, 100];

export function PackagesPage() {
  const [pageSize, setPageSize] = useState(30);
  const [filters, setFilters] = useState<PackageFilters>(noPackageFilters);
  const [editing, setEditing] = useState<Package | null>(null);
  const [deleting, setDeleting] = useState<Package | null>(null);
  const [version, setVersion] = useState(0);
  const page = usePage<Package>('Packages/Employee/Page', { pageSize, filters: packageFilterParams(filters), version });

  const changeFilter = (name: keyof PackageFilters, value: string) => setFilters((previous) => ({ ...previous, [name]: value }));
  const reload = () => setVersion(version + 1);
  const dialogOpen = editing !== null || deleting !== null;

  return (
    <section>
      <h4 className="mb-3">{pl.menuGeneral}</h4>
      <PackageFilterFields values={filters} onChange={changeFilter} />
      {page.failed && <MessageError text={pl.loadFailed} />}
      <div className="table-responsive">
        <table className="table table-hover align-middle">
          <thead>
            <tr>
              <th scope="col">{pl.colId}</th>
              <th scope="col">{pl.weightLabel}</th>
              <th scope="col">{pl.pkHeightMm}</th>
              <th scope="col">{pl.pkLengthMm}</th>
              <th scope="col">{pl.pkCostUsd}</th>
              <th scope="col">{pl.colStatus}</th>
              <th scope="col" />
            </tr>
          </thead>
          <tbody>
            {page.rows.map((parcel) => (
              <tr key={parcel.id} data-testid="row" data-id={parcel.id}>
                <td data-testid="cell-id">{parcel.id}</td>
                <td data-testid="cell-weight">{parcel.weight}</td>
                <td data-testid="cell-height">{parcel.height}</td>
                <td data-testid="cell-length">{parcel.length}</td>
                <td data-testid="cell-cost" translate="no">{money(parcel.cost)}</td>
                <td data-testid="cell-status">{pl.pkStatusNames[parcel.status]}</td>
                <td className="text-end text-nowrap">
                  <button type="button" className="btn btn-sm btn-outline-primary me-1" data-testid="edit" onClick={() => setEditing(parcel)}>
                    {pl.edit}
                  </button>
                  <button type="button" className="btn btn-sm btn-outline-danger" data-testid="delete" onClick={() => setDeleting(parcel)}>
                    {pl.delete}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {!dialogOpen && (
        <PageBar
          pageIndex={page.pageIndex}
          pageCount={page.pageCount}
          onPageChange={page.setPageIndex}
          pageSize={pageSize}
          pageSizes={pageSizes}
          onPageSizeChange={setPageSize}
        />
      )}
      {editing !== null && (
        <PackageEditDialog
          pkg={editing}
          onClose={() => setEditing(null)}
          onChanged={() => {
            setEditing(null);
            reload();
          }}
        />
      )}
      {deleting !== null && (
        <PackageDeleteDialog
          pkg={deleting}
          onClose={() => setDeleting(null)}
          onDeleted={() => {
            setDeleting(null);
            reload();
          }}
        />
      )}
    </section>
  );
}

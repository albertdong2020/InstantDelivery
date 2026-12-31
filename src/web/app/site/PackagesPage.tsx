// 我的包裹：每页固定 20 条，最新的在前（API 固定按编号降序）
import { MessageError } from '../shared/Message';
import { PageBar } from '../shared/PageBar';
import type { AddressField } from '../shared/address';
import { usePage } from '../shared/usePage';
import { pl } from '../text/pl';

interface PackageRow {
  id: number;
  status: string;
  statusDescription: string;
  weight: number;
  length: number;
  width: number;
  height: number;
  shippingAddress: Partial<Record<AddressField, string | null>> | null;
}

const PAGE_SIZE = 20;

export function PackagesPage() {
  const page = usePage<PackageRow>('Customers/Packages/Page', { pageSize: PAGE_SIZE });
  return (
    <section>
      <h2>{pl.navPackages}</h2>
      {page.failed && <MessageError text={pl.loadFailed} />}
      <div className="table-responsive">
        <table className="table table-striped table-hover align-middle">
          <thead>
            <tr>
              <th>{pl.colId}</th>
              <th>{pl.colStatus}</th>
              <th>{pl.colAddress}</th>
              <th>{pl.colWeight}</th>
              <th>{pl.colDimensions}</th>
            </tr>
          </thead>
          <tbody>
            {page.rows.map((parcel) => (
              <tr key={parcel.id} data-testid="row" data-id={parcel.id}>
                <td>{parcel.id}</td>
                <td data-testid="cell-status">{parcel.statusDescription}</td>
                <td>
                  {parcel.shippingAddress?.street} {parcel.shippingAddress?.number}<br />
                  {parcel.shippingAddress?.postalCode} {parcel.shippingAddress?.city}<br />
                  {parcel.shippingAddress?.country}
                </td>
                <td data-testid="cell-weight">{parcel.weight} {pl.weightUnit}</td>
                <td>{parcel.length} × {parcel.width} × {parcel.height} {pl.dimensionsUnit}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <PageBar pageIndex={page.pageIndex} pageCount={page.pageCount} onPageChange={page.setPageIndex} />
    </section>
  );
}

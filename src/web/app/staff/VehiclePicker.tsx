// 空闲车辆的表：点一行选中，选中的行有“已选”标记。分页是自己的（PageBar 在这个弹窗里）。
// 读取失败时显示出错提示。
import { useState } from 'react';
import { MessageError } from '../shared/Message';
import { PageBar } from '../shared/PageBar';
import { usePage } from '../shared/usePage';
import { pl } from '../text/pl';
import type { Vehicle } from './vehicle';

const pageSizes = [10, 20, 30, 40, 50, 100];

interface Props {
  /** 选中车的编号，空字符串是没选 */
  selectedId: string;
  onPick: (id: number) => void;
}

export function VehiclePicker({ selectedId, onPick }: Props) {
  const [pageSize, setPageSize] = useState(30);
  const page = usePage<Vehicle>('Vehicles/Available/Page', { pageSize });

  return (
    <div>
      <h6 className="mt-2">{pl.vehAvailable}</h6>
      {page.failed && <MessageError text={pl.loadFailed} />}
      <div className="table-responsive">
        <table className="table table-sm table-hover align-middle">
          <thead>
            <tr>
              <th scope="col">{pl.vehRegistration}</th>
              <th scope="col">{pl.vehBrand}</th>
              <th scope="col">{pl.vehModel}</th>
              <th scope="col">{pl.vehPayload}</th>
              <th scope="col" />
            </tr>
          </thead>
          <tbody>
            {page.rows.map((vehicle) => {
              const chosen = String(vehicle.id) === selectedId;
              return (
                <tr
                  key={vehicle.id}
                  data-testid="option"
                  data-id={vehicle.id}
                  className={chosen ? 'table-primary' : undefined}
                  aria-selected={chosen}
                  style={{ cursor: 'pointer' }}
                  onClick={() => onPick(vehicle.id)}
                >
                  <td>{vehicle.registrationNumber}</td>
                  <td>{vehicle.brand ?? ''}</td>
                  <td>{vehicle.model ?? ''}</td>
                  <td>{vehicle.payload}</td>
                  <td>{chosen && <span className="badge bg-primary">{pl.vehSelected}</span>}</td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
      {!page.failed && page.rows.length === 0 && <p className="text-secondary">{pl.vehNoneFree}</p>}
      <PageBar
        pageIndex={page.pageIndex}
        pageCount={page.pageCount}
        onPageChange={page.setPageIndex}
        pageSize={pageSize}
        pageSizes={pageSizes}
        onPageSizeChange={setPageSize}
      />
    </div>
  );
}

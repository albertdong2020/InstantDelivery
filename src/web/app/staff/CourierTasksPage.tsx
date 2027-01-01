// 快递员的任务：只有自己的包裹，每个包裹一张卡片（手机上一列）。筛选编号、状态，分页。
// 点“Dostarczona”或“Zostawione awizo”立即提交；成功后重新读列表，失败时列表不动，显示错误。
import { useState } from 'react';
import { api } from '../shared/api';
import { MessageError } from '../shared/Message';
import { PageBar } from '../shared/PageBar';
import { usePage } from '../shared/usePage';
import { pl } from '../text/pl';
import { CourierPackageCard } from './CourierPackageCard';
import { PackageFilterFields } from './PackageFilters';
import { noPackageFilters, packageFilterParams, type Package, type PackageFilters } from './package';

const pageSizes = [10, 20, 30, 40, 50, 100];

export function CourierTasksPage() {
  const [pageSize, setPageSize] = useState(30);
  const [filters, setFilters] = useState<PackageFilters>(noPackageFilters);
  const [version, setVersion] = useState(0);
  // 每张卡片自己的提交中状态：一张没结束，另一张的点击不能把它的按钮重新打开
  const [busyIds, setBusyIds] = useState<number[]>([]);
  const [actionFailed, setActionFailed] = useState(false);
  const page = usePage<Package>('Packages/LoggedEmployee/Page', { pageSize, filters: packageFilterParams(filters), version });

  const changeFilter = (name: keyof PackageFilters, value: string) => setFilters((previous) => ({ ...previous, [name]: value }));

  const submit = (id: number, path: string) => {
    if (busyIds.includes(id)) {
      return;
    }
    setBusyIds((previous) => [...previous, id]);
    setActionFailed(false);
    api('POST', path, id)
      .then(() => setVersion((previous) => previous + 1))
      .catch(() => setActionFailed(true))
      .finally(() => setBusyIds((previous) => previous.filter((busyId) => busyId !== id)));
  };

  return (
    <section>
      <h4 className="mb-3">{pl.menuTasks}</h4>
      <PackageFilterFields values={filters} onChange={changeFilter} withEmployee={false} />
      {page.failed && <MessageError text={pl.loadFailed} />}
      {actionFailed && <MessageError text={pl.courierActionFailed} />}
      <div className="row row-cols-1 row-cols-md-2 row-cols-xl-3 g-3">
        {page.rows.map((pkg) => (
          <div className="col" key={pkg.id}>
            <CourierPackageCard
              pkg={pkg}
              busy={busyIds.includes(pkg.id)}
              onDelivered={() => submit(pkg.id, 'Packages/MarkAsDelivered')}
              onNoticeLeft={() => submit(pkg.id, 'Packages/DetachPackageFromEmployee')}
            />
          </div>
        ))}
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

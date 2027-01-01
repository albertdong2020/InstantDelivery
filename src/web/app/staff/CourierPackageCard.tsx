// 快递员任务列表里的一张卡片：编号、重量、尺寸、费用、状态、完整地址，两个按钮。
// 按钮点了立即提交，没有确认。提交中这张卡片的两个按钮都禁用。
import { addressFrom } from '../shared/address';
import { pl } from '../text/pl';
import { money, type Package } from './package';

interface Props {
  pkg: Package;
  busy: boolean;
  onDelivered: () => void;
  onNoticeLeft: () => void;
}

export function CourierPackageCard({ pkg, busy, onDelivered, onNoticeLeft }: Props) {
  const address = addressFrom(pkg.shippingAddress);
  const facts: { name: string; label: string; value: string }[] = [
    { name: 'weight', label: pl.weightLabel, value: String(pkg.weight) },
    { name: 'height', label: pl.pkHeightMm, value: String(pkg.height) },
    { name: 'width', label: pl.pkWidthMm, value: String(pkg.width) },
    { name: 'length', label: pl.pkLengthMm, value: String(pkg.length) },
    { name: 'cost', label: pl.pkCostUsd, value: money(pkg.cost) },
    { name: 'status', label: pl.colStatus, value: pl.pkStatusNames[pkg.status] },
  ];

  return (
    <article className="card h-100 shadow-sm" data-testid="row" data-id={pkg.id}>
      <div className="card-body">
        <h5 className="card-title">
          {pl.colId} <span data-testid="cell-id">{pkg.id}</span>
        </h5>
        <dl className="row small mb-2">
          {facts.map(({ name, label, value }) => (
            <div className="col-6" key={name}>
              <dt>{label}</dt>
              <dd data-testid={`cell-${name}`} translate={name === 'cost' ? 'no' : undefined}>{value}</dd>
            </div>
          ))}
        </dl>
        <div className="small">
          <div className="fw-semibold">{pl.pkAddress}</div>
          <div data-testid="cell-address">
            <div>{`${address.street} ${address.number}`.trim()}</div>
            <div>{`${address.postalCode} ${address.city}`.trim()}</div>
            <div>{`${address.state} ${address.country}`.trim()}</div>
          </div>
        </div>
      </div>
      <div className="card-footer bg-white d-grid gap-2 d-sm-flex">
        <button type="button" className="btn btn-primary" data-testid="delivered" disabled={busy} onClick={onDelivered}>
          {pl.courierDelivered}
        </button>
        <button type="button" className="btn btn-outline-secondary" data-testid="notice-left" disabled={busy} onClick={onNoticeLeft}>
          {pl.courierNoticeLeft}
        </button>
      </div>
    </article>
  );
}

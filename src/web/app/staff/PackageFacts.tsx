// 包裹的资料，全部只读：老界面看起来能改，其实不会保存，所以这里只显示。
import { addressFrom } from '../shared/address';
import { pl } from '../text/pl';
import { money, type Package } from './package';

interface Props {
  pkg: Package;
  /** 负责人的姓名；没有人时是空字符串 */
  deliverer: string;
}

export function PackageFacts({ pkg, deliverer }: Props) {
  const address = addressFrom(pkg.shippingAddress);
  const facts: { name: string; label: string; value: string }[] = [
    { name: 'weight', label: pl.weightLabel, value: String(pkg.weight) },
    { name: 'height', label: pl.heightLabel, value: String(pkg.height) },
    { name: 'width', label: pl.widthLabel, value: String(pkg.width) },
    { name: 'length', label: pl.lengthLabel, value: String(pkg.length) },
    { name: 'cost', label: pl.pkCost, value: money(pkg.cost) },
    { name: 'status', label: pl.colStatus, value: pl.pkStatusNames[pkg.status] },
    { name: 'street', label: pl.street, value: address.street },
    { name: 'number', label: pl.number, value: address.number },
    { name: 'city', label: pl.city, value: address.city },
    { name: 'postalCode', label: pl.postalCode, value: address.postalCode },
    { name: 'state', label: pl.state, value: address.state },
    { name: 'country', label: pl.country, value: address.country },
    { name: 'employee', label: pl.pkDeliverer, value: deliverer },
  ];
  return (
    <dl className="row mb-3">
      {facts.map(({ name, label, value }) => (
        <div className="col-sm-6" key={name}>
          <dt>{label}</dt>
          <dd data-testid={`value-${name}`} translate={name === 'cost' ? 'no' : undefined}>{value}</dd>
        </div>
      ))}
    </dl>
  );
}

// 统计图旁边的数字：每一项一个 stat-<JSON 里的名字>，只放数字，取整，不加千位分隔符。
export interface StatNumber {
  key: string;
  label: string;
  value: number;
}

export function StatNumbers({ items }: { items: StatNumber[] }) {
  return (
    <table className="table table-sm mt-3">
      <tbody>
        {items.map(({ key, label, value }) => (
          <tr key={key}>
            <th scope="row" className="fw-normal">{label}</th>
            <td className="text-end" data-testid={`stat-${key}`}>{Math.trunc(value)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}

// 寄件人：只读，从 Customers/Address 取。还没回来时显示“正在加载”，失败时显示出错。
import { MessageError } from '../../shared/Message';
import { pl } from '../../text/pl';
import { useSend } from './SendContext';

export function SenderBlock({ testid }: { testid: string }) {
  const { state } = useSend();
  const { sender, senderFailed } = state;
  return (
    <div>
      <h4 className="h5">{pl.senderHeading}</h4>
      {sender !== null && (
        <div data-testid={testid}>
          {sender.name}<br />
          {sender.address.street} {sender.address.number}<br />
          {sender.address.postalCode} {sender.address.city}<br />
          {sender.address.country}
        </div>
      )}
      {sender === null && senderFailed && <MessageError text={pl.loadFailed} />}
      {sender === null && !senderFailed && <p>{pl.loading}</p>}
    </div>
  );
}

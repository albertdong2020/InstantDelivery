// 寄件第 3 步：汇总，“寄出”就是 POST Customers/SendPackage。
// 成功后先跳到我的包裹，再清空填过的内容：反过来的话，清空后“没做完前面的步骤”会把人送回第 1 步。
import { useState } from 'react';
import { Navigate, useNavigate } from 'react-router';
import { api } from '../../shared/api';
import { addressBody } from '../../shared/address';
import { MessageError } from '../../shared/Message';
import { pl } from '../../text/pl';
import { SenderBlock } from './SenderBlock';
import { useSend } from './SendContext';
import { recipientDone, sizeDone } from './sendRules';

function money(amount: number): string {
  return amount.toLocaleString('pl-PL', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
}

export function SummaryStep() {
  const { state, reset } = useSend();
  const navigate = useNavigate();
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);
  // 寄出成功以后：清空和跳转之间，这一步不能再把人送回第 1 步
  const [sent, setSent] = useState(false);

  const { sender, recipient, size, cost } = state;
  if (sent) {
    return null;
  }
  if (!recipientDone(recipient) || !sizeDone(size) || cost === null) {
    return <Navigate to="/portal/send/address" replace />;
  }

  async function send() {
    if (sender === null) {
      return;
    }
    setBusy(true);
    setFailed(false);
    try {
      await api('POST', 'Customers/SendPackage', {
        weight: Number(size.weight),
        length: Number(size.length),
        width: Number(size.width),
        height: Number(size.height),
        sender: sender.name,
        recipient: recipient.recipient,
        shippingAddress: addressBody(recipient),
      });
    } catch {
      setFailed(true);
      setBusy(false);
      return;
    }
    setSent(true);
    navigate('/portal/packages');
    reset();
  }

  return (
    <div className="row">
      <div className="col-md-4 mb-4">
        <SenderBlock testid="summary-sender" />
      </div>
      <div className="col-md-4 mb-4">
        <h4 className="h5">{pl.recipientHeading}</h4>
        <div data-testid="summary-recipient">
          {recipient.recipient}<br />
          {recipient.street} {recipient.number}<br />
          {recipient.postalCode} {recipient.city}<br />
          {recipient.state !== '' && <>{recipient.state}<br /></>}
          {recipient.country}
        </div>
      </div>
      <div className="col-md-4 mb-4">
        <h4 className="h5">{pl.dimensionsHeading}</h4>
        {pl.lengthShort}: {size.length} {pl.dimensionsUnit}<br />
        {pl.widthShort}: {size.width} {pl.dimensionsUnit}<br />
        {pl.heightShort}: {size.height} {pl.dimensionsUnit}<br />
        {pl.weightShort}: {size.weight} {pl.weightUnit}
      </div>
      <div className="col-md-6">
        <h4 className="h5">{pl.paymentMethod}</h4>
        <div className="form-check">
          <input className="form-check-input" type="radio" id="field-payment" name="payment" data-testid="field-payment" checked readOnly />
          <label className="form-check-label" htmlFor="field-payment">{pl.paymentOnDelivery}</label>
        </div>
        <p className="mt-3 fs-5">
          {pl.totalCost}: <span data-testid="summary-cost">{money(cost)} {pl.currency}</span>
        </p>
        {failed && <MessageError text={pl.sendFailed} />}
        <button type="button" className="btn btn-primary" data-testid="submit" disabled={busy || sender === null} onClick={() => void send()}>
          {pl.sendSubmit}
        </button>
      </div>
    </div>
  );
}

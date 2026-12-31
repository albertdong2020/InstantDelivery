// 寄件第 1 步：寄件人（只读）和收件人。每次输入都存进上下文；点“下一步”只做校验和跳转。
import { useEffect } from 'react';
import { useNavigate } from 'react-router';
import { AddressFields } from '../../shared/AddressFields';
import { TextField } from '../../shared/TextField';
import { fieldProps, useForm } from '../../shared/useForm';
import { pl } from '../../text/pl';
import { SenderBlock } from './SenderBlock';
import { useSend, type Recipient } from './SendContext';
import { recipientRules } from './sendRules';

export function AddressStep() {
  const { state, saveRecipient } = useSend();
  const navigate = useNavigate();
  const form = useForm<Recipient>(state.recipient, () => recipientRules, () => {
    navigate('/portal/send/dimensions');
    return Promise.resolve(null);
  });

  useEffect(() => {
    saveRecipient(form.values);
  }, [form.values]);

  return (
    <div className="row">
      <div className="col-md-3 mb-4">
        <SenderBlock testid="sender" />
      </div>
      <div className="col-md-9">
        <h4 className="h5">{pl.recipientHeading}</h4>
        <form onSubmit={form.submit} noValidate className="col-lg-8">
          <TextField {...fieldProps(form, 'recipient')} label={pl.recipientName} />
          <AddressFields values={form.values} onChange={(name, value) => form.set(name, value)} errors={form.errors} />
          <button type="submit" className="btn btn-primary" data-testid="submit" disabled={form.busy}>
            {pl.next}
          </button>
        </form>
      </div>
    </div>
  );
}

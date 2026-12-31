// 我的资料的表单。电话必填（UpdateProfile 要求），地址六项选填。
import { api } from '../shared/api';
import { addressBody, addressFrom, type Address, type AddressField } from '../shared/address';
import { AddressFields } from '../shared/AddressFields';
import { required, type Rule } from '../shared/form';
import { NoticeBar } from '../shared/NoticeBar';
import { TextField } from '../shared/TextField';
import { fieldProps, useForm, type Notice } from '../shared/useForm';
import { pl } from '../text/pl';

export interface CustomerProfile {
  firstName: string;
  lastName: string;
  rankDescription: string;
  phoneNumber: string | null;
  address: Partial<Record<AddressField, string | null>> | null;
}

type Values = Record<'firstName' | 'lastName' | 'phoneNumber', string> & Address;

const rulesOf = (): Record<string, Rule[]> => ({
  firstName: [required(pl.required)],
  lastName: [required(pl.required)],
  phoneNumber: [required(pl.required)],
});

interface Props {
  profile: CustomerProfile;
  onSaved: (names: { firstName: string; lastName: string }) => void;
}

export function ProfileForm({ profile, onSaved }: Props) {
  const send = async (values: Values): Promise<Notice | null> => {
    try {
      await api('POST', 'Customers/UpdateProfile', {
        firstName: values.firstName,
        lastName: values.lastName,
        phoneNumber: values.phoneNumber,
        address: addressBody(values),
      });
    } catch {
      return { kind: 'error', text: pl.profileFailed };
    }
    onSaved({ firstName: values.firstName, lastName: values.lastName });
    return { kind: 'success', text: pl.profileSaved };
  };

  const form = useForm<Values>(
    {
      firstName: profile.firstName,
      lastName: profile.lastName,
      phoneNumber: profile.phoneNumber ?? '',
      ...addressFrom(profile.address),
    },
    rulesOf,
    send,
  );

  return (
    <form onSubmit={form.submit} noValidate data-testid="form-profile">
      <h5>{pl.profileChange}</h5>
      <TextField {...fieldProps(form, 'firstName')} label={pl.firstName} />
      <TextField {...fieldProps(form, 'lastName')} label={pl.lastName} />
      <TextField {...fieldProps(form, 'phoneNumber')} label={pl.phoneNumber} />
      <AddressFields values={form.values} onChange={form.set} />
      <NoticeBar notice={form.notice} />
      <button type="submit" className="btn btn-primary" data-testid="submit" disabled={form.busy}>
        {pl.profileSave}
      </button>
    </form>
  );
}

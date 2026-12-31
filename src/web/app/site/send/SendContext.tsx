// 寄件三步共用的内存状态（React context）。不用浏览器存储：刷新后从头开始；后退、前进时还在。
// 输入一改就存进来。寄件人资料是单独异步取的，回来时只改“寄件人”这一项，不动已经填的内容。
import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import { api } from '../../shared/api';
import { addressFrom, blankAddress, type Address, type AddressField } from '../../shared/address';

export type Recipient = Address & { recipient: string };

export type Size = {
  length: string;
  width: string;
  height: string;
  weight: string;
};

export interface Sender {
  name: string;
  address: Address;
}

export interface SendState {
  sender: Sender | null;
  senderFailed: boolean;
  recipient: Recipient;
  size: Size;
  /** 按当前尺寸算出的运费；尺寸一改就清掉，要重新问 */
  cost: number | null;
}

export const blankRecipient: Recipient = { recipient: '', ...blankAddress };
export const blankSize: Size = { length: '', width: '', height: '', weight: '' };
const initial: SendState = { sender: null, senderFailed: false, recipient: blankRecipient, size: blankSize, cost: null };

interface SendContextValue {
  state: SendState;
  saveRecipient: (value: Recipient) => void;
  saveSize: (value: Size) => void;
  saveCost: (size: Size, cost: number) => void;
  /** 寄出以后清空填过的内容（寄件人保留） */
  reset: () => void;
}

const SendContext = createContext<SendContextValue | null>(null);

interface CustomerAddress {
  firstName: string;
  lastName: string;
  address: Partial<Record<AddressField, string | null>> | null;
}

function sameSize(a: Size, b: Size): boolean {
  return a.length === b.length && a.width === b.width && a.height === b.height && a.weight === b.weight;
}

export function SendProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<SendState>(initial);

  useEffect(() => {
    let current = true;
    api<CustomerAddress>('GET', 'Customers/Address')
      .then((loaded) => {
        if (!current) {
          return;
        }
        if (loaded === null) {
          setState((previous) => ({ ...previous, senderFailed: true }));
          return;
        }
        const sender: Sender = { name: `${loaded.firstName} ${loaded.lastName}`, address: addressFrom(loaded.address) };
        setState((previous) => ({ ...previous, sender }));
      })
      .catch(() => {
        if (current) {
          setState((previous) => ({ ...previous, senderFailed: true }));
        }
      });
    return () => {
      current = false;
    };
  }, []);

  const value: SendContextValue = {
    state,
    saveRecipient: (recipient) => setState((previous) => ({ ...previous, recipient })),
    saveSize: (size) => setState((previous) => ({ ...previous, size, cost: sameSize(previous.size, size) ? previous.cost : null })),
    saveCost: (size, cost) => setState((previous) => (sameSize(previous.size, size) ? { ...previous, cost } : previous)),
    reset: () => setState((previous) => ({ ...initial, sender: previous.sender, senderFailed: previous.senderFailed })),
  };

  return <SendContext.Provider value={value}>{children}</SendContext.Provider>;
}

export function useSend(): SendContextValue {
  const value = useContext(SendContext);
  if (value === null) {
    throw new Error('缺少 SendProvider');
  }
  return value;
}

// 地址的六项，字段名和 API 的 AddressDto 一样。表单里是六个独立的输入框。
import { orNull } from './form';

export type AddressField = 'street' | 'number' | 'postalCode' | 'city' | 'state' | 'country';
export type Address = Record<AddressField, string>;

export const blankAddress: Address = { street: '', number: '', postalCode: '', city: '', state: '', country: '' };

/** 从 API 的地址转成表单的值；没有的记成空字符串 */
export function addressFrom(dto: Partial<Record<AddressField, string | null>> | null): Address {
  return {
    street: dto?.street ?? '',
    number: dto?.number ?? '',
    postalCode: dto?.postalCode ?? '',
    city: dto?.city ?? '',
    state: dto?.state ?? '',
    country: dto?.country ?? '',
  };
}

/** 发给 API 的地址：地址本身总是一个对象，没填的字段传 null */
export function addressBody(address: Address): Record<AddressField, string | null> {
  return {
    street: orNull(address.street),
    number: orNull(address.number),
    postalCode: orNull(address.postalCode),
    city: orNull(address.city),
    state: orNull(address.state),
    country: orNull(address.country),
  };
}

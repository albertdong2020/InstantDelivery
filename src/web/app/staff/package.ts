// 包裹的数据形状和筛选的参数。字段名和 API 的 PackageDto 一样（驼峰）。
import type { AddressField } from '../shared/address';

export type PackageStatus = 'InWarehouse' | 'AtClientsLocation' | 'ToPickUp' | 'InDelivery' | 'Delivered' | 'NoticeLeft';

export interface Package {
  id: number;
  weight: number;
  height: number;
  width: number;
  length: number;
  cost: number;
  status: PackageStatus;
  shippingAddress: Record<AddressField, string | null> | null;
}

export type StatusFilter = 'All' | 'New' | 'ToPickUp' | 'InDelivery' | 'Delivered';

export interface PackageFilters {
  id: string;
  employeeId: string;
  status: StatusFilter;
}

export const noPackageFilters: PackageFilters = { id: '', employeeId: '', status: 'All' };

/** 发给 API 的筛选参数名：首字母大写；状态的值就是 API 认的五个名字 */
export const packageFilterParams = (values: PackageFilters): Record<string, string> => ({
  Id: values.id,
  EmployeeId: values.employeeId,
  Status: values.status,
});

/** 两位小数，只认小数点 */
export const money = (value: number): string => value.toFixed(2);

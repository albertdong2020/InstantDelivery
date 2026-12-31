// 车辆的数据形状、校验规则和发给 API 的正文。
// 车的型号（品牌、型号、载重、三个尺寸）和车的数据一起来：改车的型号，同型号的车都会变（API 的已知 bug 13，照旧）。
import { matches, required, type Rule } from '../shared/form';
import { pl } from '../text/pl';

export interface Vehicle {
  id: number;
  registrationNumber: string;
  vehicleModelId: number;
  brand: string | null;
  model: string | null;
  payload: number;
  availableSpaceX: number;
  availableSpaceY: number;
  availableSpaceZ: number;
}

/** 车型列表（GET Vehicles/Models）里的一项：添加车时选 */
export interface VehicleModelOption {
  id: number;
  brand: string;
  model: string;
}

/** 型号的字段都是字符串（输入框里的值）；提交时才转成数字 */
export type TypeValues = {
  brand: string;
  model: string;
  payload: string;
  availableSpaceX: string;
  availableSpaceY: string;
  availableSpaceZ: string;
};

const WHOLE = /^[0-9]+$/;
const DECIMAL = /^[0-9]+(\.[0-9]+)?$/;

export const typeRules: Record<keyof TypeValues, Rule[]> = {
  brand: [required(pl.required)],
  model: [required(pl.required)],
  payload: [required(pl.required), matches(WHOLE, pl.vehWholeNumber)],
  availableSpaceX: [required(pl.required), matches(DECIMAL, pl.notANumber)],
  availableSpaceY: [required(pl.required), matches(DECIMAL, pl.notANumber)],
  availableSpaceZ: [required(pl.required), matches(DECIMAL, pl.notANumber)],
};

/** 型号的正文：数字传数字 */
export function typeBody(values: TypeValues) {
  return {
    brand: values.brand,
    model: values.model,
    payload: Number(values.payload),
    availableSpaceX: Number(values.availableSpaceX),
    availableSpaceY: Number(values.availableSpaceY),
    availableSpaceZ: Number(values.availableSpaceZ),
  };
}

/** 从车转成输入框里的字符串 */
export function typeValuesOf(vehicle: Vehicle): TypeValues {
  return {
    brand: vehicle.brand ?? '',
    model: vehicle.model ?? '',
    payload: String(vehicle.payload),
    availableSpaceX: String(vehicle.availableSpaceX),
    availableSpaceY: String(vehicle.availableSpaceY),
    availableSpaceZ: String(vehicle.availableSpaceZ),
  };
}

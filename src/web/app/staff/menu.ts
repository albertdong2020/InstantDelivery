// 员工门户的菜单、路径和允许的角色：只在这一张表里写。路由和菜单都从它来。
// name 是 data-testid 的 nav- 后面的部分；path 是 /staff/ 后面的部分；roles 是允许进入的角色（见 shared/roles.ts）。
import type { ComponentType } from 'react';
import { role } from '../shared/roles';
import { pl } from '../text/pl';
import { EmployeeAddPage } from './EmployeeAddPage';
import { EmployeePackagesPage } from './EmployeePackagesPage';
import { EmployeesPage } from './EmployeesPage';
import { EmployeesVehiclesPage } from './EmployeesVehiclesPage';
import { FinancePage } from './FinancePage';
import { GeneralPage } from './GeneralPage';
import { PackageAddPage } from './PackageAddPage';
import { PackagesPage } from './PackagesPage';
import { PasswordPage } from './PasswordPage';
import { CourierProfilePage } from './CourierProfilePage';
import { CourierTasksPage } from './CourierTasksPage';
import { MapPlaceholderPage } from './MapPlaceholderPage';
import { UsersPage } from './UsersPage';
import { VehicleAddPage } from './VehicleAddPage';
import { VehicleAssignPage } from './VehicleAssignPage';
import { VehiclesPage } from './VehiclesPage';

export interface StaffPage {
  name: string;
  path: string;
  group: string;
  label: string;
  roles: number[];
  Page: ComponentType;
}

const everyone = [role.admin, role.courier, role.clerk];
const clerk = [role.clerk];
const courier = [role.courier];
const admin = [role.admin];

export const staffPages: StaffPage[] = [
  { name: 'users', path: 'users', group: pl.groupAdmin, label: pl.menuUsers, roles: admin, Page: UsersPage },
  { name: 'password', path: 'password', group: pl.groupAccount, label: pl.menuPassword, roles: everyone, Page: PasswordPage },

  { name: 'employees', path: 'employees', group: pl.groupHr, label: pl.menuGeneral, roles: clerk, Page: EmployeesPage },
  { name: 'employees-new', path: 'employees/new', group: pl.groupHr, label: pl.menuEmployeesNew, roles: clerk, Page: EmployeeAddPage },
  { name: 'employees-packages', path: 'employees/packages', group: pl.groupHr, label: pl.menuEmployeesPackages, roles: clerk, Page: EmployeePackagesPage },
  { name: 'employees-vehicles', path: 'employees/vehicles', group: pl.groupHr, label: pl.menuEmployeesVehicles, roles: clerk, Page: EmployeesVehiclesPage },
  { name: 'vehicles', path: 'vehicles', group: pl.groupVehicles, label: pl.menuGeneral, roles: clerk, Page: VehiclesPage },
  { name: 'vehicles-new', path: 'vehicles/new', group: pl.groupVehicles, label: pl.menuVehiclesNew, roles: clerk, Page: VehicleAddPage },
  { name: 'vehicles-assign', path: 'vehicles/assign', group: pl.groupVehicles, label: pl.menuVehiclesAssign, roles: clerk, Page: VehicleAssignPage },
  { name: 'packages', path: 'packages', group: pl.groupPackages, label: pl.menuGeneral, roles: clerk, Page: PackagesPage },
  { name: 'packages-new', path: 'packages/new', group: pl.groupPackages, label: pl.menuPackagesNew, roles: clerk, Page: PackageAddPage },
  { name: 'statistics-finance', path: 'statistics/finance', group: pl.groupStatistics, label: pl.menuStatisticsFinance, roles: clerk, Page: FinancePage },
  { name: 'statistics-general', path: 'statistics/general', group: pl.groupStatistics, label: pl.menuStatisticsGeneral, roles: clerk, Page: GeneralPage },

  { name: 'profile', path: 'profile', group: pl.groupCourier, label: pl.menuProfile, roles: courier, Page: CourierProfilePage },
  { name: 'tasks', path: 'tasks', group: pl.groupCourier, label: pl.menuTasks, roles: courier, Page: CourierTasksPage },
  { name: 'map', path: 'map', group: pl.groupCourier, label: pl.menuMap, roles: courier, Page: MapPlaceholderPage },
];

import { ADDRESS, errors, expect, fill, newCustomer, parcel, row, shot, signIn, t, test, unique } from './kit.mjs';

const HISTORY = async (api, id) => (await (await api()).get(`Packages/${id}/History`)).map((e) => e.eventType);

/** A courier who may be offered: has a big car and carries something light already (known bug 8 needs that) */
async function courierWithCar(api) {
  const office = await api('employee');
  const couriers = await office.rows('Employees/Packages/Page');
  const id = couriers.find((e) => e.id !== 1 && e.packages.length === 0)?.id ?? couriers.find((e) => e.id !== 1).id;
  const vehicleModelId = await (await office.send('POST', 'Vehicles/Models', {
    brand: 'Man', model: unique(), payload: 90000, availableSpaceX: 1, availableSpaceY: 1, availableSpaceZ: 1 })).json();
  const registrationNumber = unique();
  await office.send('POST', 'Vehicles', { registrationNumber, vehicleModelId });
  const [car] = await office.rows('Vehicles/Page', 'RegistrationNumber=' + registrationNumber);
  await office.send('POST', `Employees/ChangeVehicle?employeeId=${id}&vehicleId=${car.id}`);
  await office.send('POST', `Packages/Assign/${await registered(api)}`, id);
  return id;
}
async function registered(api) {
  const office = await api('employee');
  await office.send('POST', 'Packages/Register', parcel());
  return Math.max(...(await office.rows('Packages/Employee/Page')).map((p) => p.id));
}
const pack = async (api, id) => (await api('employee')).get('Packages/' + id);
async function open(page, id) {
  await page.goto('/staff/packages');
  await t(page, 'filter-id').fill(String(id));
  await t(row(page, id), 'edit').click();
  await expect(t(page, 'dialog')).toBeVisible();
}

test('registering a package; the cost follows the sizes', async ({ page, api }) => {
  const before = Math.max(...(await (await api('employee')).rows('Packages/Employee/Page')).map((p) => p.id));
  await signIn(page, 'employee');
  await page.goto('/staff/packages/new');
  await t(page, 'submit').click();
  await errors(page, 'weight', 'height', 'width', 'length');
  await fill(page, { weight: 5, length: 40, width: 30, height: 20 });
  await expect(t(page, 'cost')).toHaveText(/9[.,]00/);                  // no button
  await fill(page, { weight: 10 });
  await expect(t(page, 'cost')).toHaveText(/18[.,]00/);
  await fill(page, ADDRESS);
  await shot(page, '13-add');
  await t(page, 'submit').click();
  await expect(page).toHaveURL(/\/staff\/packages$/);
  const now = await (await api('employee')).rows('Packages/Employee/Page');
  expect(now.find((p) => p.id > before)).toMatchObject({ weight: 10, length: 40, width: 30, height: 20, cost: 18, status: 'InWarehouse', shippingAddress: ADDRESS });
});

test('package list: filters and pages', async ({ page, api }) => {
  const office = await api('employee');
  const ask = (query) => office.get(`Packages/Employee/Page?PageSize=30&PageIndex=1&${query}`);
  await signIn(page, 'employee');
  await page.goto('/staff/packages');
  await expect(t(page, 'row')).toHaveCount(30);
  await shot(page, '13-packages');
  await t(page, 'page-next').click();
  await expect(t(page, 'page-current')).toHaveText('2');
  await t(page, 'filter-status').selectOption('New');                   // did nothing in the old program (known bug 9)
  await expect(t(page, 'page-current')).toHaveText('1');
  const fresh = await ask('Status=New');
  await expect(t(page, 'page-count')).toHaveText(String(fresh.pageCount));
  await expect(row(page, fresh.pageCollection[0].id)).toBeVisible();
  await t(page, 'filter-status').selectOption('All');
  await t(page, 'filter-id').fill('15');
  await expect(t(page, 'row')).toHaveCount((await ask('Id=15')).pageCollection.length);
  await t(page, 'filter-id').fill('');
  const busy = (await office.rows('Employees/Packages/Page')).find((e) => e.packages.length > 0);
  await t(page, 'filter-employeeId').fill(String(busy.id));
  await expect(t(page, 'row')).toHaveCount(Math.min(busy.packages.length, 30));
});

test('assigning a package, then marking it delivered', async ({ page, api }) => {
  const courier = await courierWithCar(api);
  const id = await registered(api);
  const dialog = t(page, 'dialog');
  await signIn(page, 'employee');
  await open(page, id);
  await expect(t(dialog, 'value-number')).toHaveText('12');            // the house number was missing in the old program
  await expect(t(dialog, 'check-in')).toHaveCount(0);
  await expect(t(dialog, 'return-to-warehouse')).toHaveCount(0);
  await t(dialog, 'submit').click();
  await expect(t(dialog, 'message-error')).toBeVisible();              // nobody chosen
  await dialog.locator(`[data-testid="option"][data-id="${courier}"]`).click();
  await shot(page, '13-assign');
  await t(dialog, 'submit').click();
  await expect(dialog).toHaveCount(0);
  expect((await pack(api, id)).status).toBe('InDelivery');
  expect((await (await api('employee')).get(`Packages/${id}/Employee`)).id).toBe(courier);

  await open(page, id);
  await expect(t(dialog, 'value-employee')).not.toBeEmpty();
  await expect(t(dialog, 'option')).toHaveCount(0);
  await t(dialog, 'field-delivered').check();
  await t(dialog, 'submit').click();
  await expect(dialog).toHaveCount(0);
  expect((await pack(api, id)).status).toBe('Delivered');
  await open(page, id);                                                 // nothing left to do
  await expect(t(dialog, 'submit')).toHaveCount(0);
});

test('a package sent on the web site can be checked in', async ({ page, api }) => {
  const customer = await api(await newCustomer(api));
  await customer.send('POST', 'Customers/SendPackage', parcel());
  const [{ id }] = await customer.rows('Customers/Packages/Page');
  const dialog = t(page, 'dialog');
  await signIn(page, 'employee');
  await open(page, id);
  await expect(t(dialog, 'submit')).toHaveCount(0);
  await expect(t(dialog, 'return-to-warehouse')).toHaveCount(0);
  await shot(page, '13-check-in');
  await t(dialog, 'check-in').click();
  await expect(dialog).toHaveCount(0);
  expect((await pack(api, id)).status).toBe('InWarehouse');
  expect(await HISTORY(api, id)).toEqual(['RegisteredInWarehouse', 'ReadyToPickFromSender']);
});

test('after a notice the package goes back to the warehouse and out again', async ({ page, api }) => {
  const courier = await courierWithCar(api);
  const id = await registered(api);
  const office = await api('employee');
  await office.send('POST', 'Packages/Assign/' + id, courier);
  await office.send('POST', 'Packages/DetachPackageFromEmployee', id);
  const dialog = t(page, 'dialog');
  await signIn(page, 'employee');
  await open(page, id);
  await expect(t(dialog, 'check-in')).toHaveCount(0);
  await t(dialog, 'return-to-warehouse').click();
  await expect(dialog).toHaveCount(0);
  expect((await pack(api, id)).status).toBe('InWarehouse');
  await open(page, id);
  await dialog.locator(`[data-testid="option"][data-id="${courier}"]`).click();
  await t(dialog, 'submit').click();
  await expect(dialog).toHaveCount(0);
  expect((await pack(api, id)).status).toBe('InDelivery');
});

test('deleting a package asks first', async ({ page, api }) => {
  const id = await registered(api);
  await signIn(page, 'employee');
  await page.goto('/staff/packages');
  await t(page, 'filter-id').fill(String(id));
  await t(row(page, id), 'delete').click();
  await t(t(page, 'dialog'), 'cancel').click();
  await t(row(page, id), 'delete').click();
  await t(t(page, 'dialog'), 'submit').click();
  await expect(row(page, id)).toHaveCount(0);
  expect(await (await api('employee')).status('Packages/' + id)).toBe(404);
});

test('both statistics show the numbers of the API', async ({ page, api }) => {
  const office = await api('employee');
  const whole = (x) => new RegExp(`^${Math.trunc(x)}$`);
  const money = await office.get('Statistics/Finance');
  await signIn(page, 'employee');
  await page.goto('/staff/statistics/finance');
  for (const [name, value] of Object.entries(money)) await expect(t(page, 'stat-' + name)).toHaveText(whole(value));
  await shot(page, '13-finance');
  const counts = await office.get('Statistics/General');
  await page.goto('/staff/statistics/general');
  for (const [name, value] of Object.entries(counts)) await expect(t(page, 'stat-' + name)).toHaveText(whole(value));
  await shot(page, '13-general');
});

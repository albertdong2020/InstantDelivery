import { errors, expect, fill, row, shot, signIn, t, test, unique } from './kit.mjs';

const TYPE = { brand: 'Skoda', payload: 700, availableSpaceX: 11, availableSpaceY: 22, availableSpaceZ: 33 };
const create = async (api) => {
  const office = await api('employee');
  const model = unique();                                               // its own model: an edit changes every car of the model (known bug 13)
  const vehicleModelId = await (await office.send('POST', 'Vehicles/Models', { ...TYPE, model })).json();
  const registrationNumber = unique();
  await office.send('POST', 'Vehicles', { registrationNumber, vehicleModelId });
  return find(api, registrationNumber);
};
const find = async (api, plate) => (await (await api('employee')).rows('Vehicles/Page', 'RegistrationNumber=' + plate))[0];

test('vehicle list: filter and pages', async ({ page, api }) => {
  const car = await create(api);
  const all = await (await api('employee')).rows('Vehicles/Page');
  await signIn(page, 'employee');
  await page.goto('/staff/vehicles');
  await expect(t(page, 'row')).toHaveCount(30);
  await shot(page, '12b-vehicles');
  await t(page, 'page-next').click();
  await expect(row(page, all[30].id)).toBeVisible();
  await t(page, 'filter-model').fill(car.model);
  await expect(t(page, 'row')).toHaveCount(1);
  await expect(t(page, 'cell-registrationNumber')).toHaveText(car.registrationNumber);
  await expect(t(page, 'page-current')).toHaveText('1');
  await t(page, 'filter-brand').fill('Nie ma takiej');
  await expect(t(page, 'row')).toHaveCount(0);
});

test('adding a car of a known model', async ({ page, api }) => {
  const [model] = await (await api('employee')).get('Vehicles/Models');
  const plate = unique();
  await signIn(page, 'employee');
  await page.goto('/staff/vehicles/new');
  await t(page, 'submit').click();
  await errors(page, 'registrationNumber', 'vehicleModelId');
  await fill(page, { registrationNumber: plate });
  await t(page, 'field-vehicleModelId').selectOption(String(model.id));
  await t(page, 'submit').click();
  await expect(page).toHaveURL(/\/staff\/vehicles$/);
  expect(await find(api, plate)).toMatchObject({ vehicleModelId: model.id });
});

test('adding a car together with a new model', async ({ page, api }) => {
  const plate = unique();
  const model = unique();
  await signIn(page, 'employee');
  await page.goto('/staff/vehicles/new');
  await t(page, 'field-newModel').check();
  await expect(t(page, 'field-vehicleModelId')).toHaveCount(0);
  await fill(page, { registrationNumber: plate });
  await t(page, 'submit').click();
  await errors(page, 'brand', 'model', 'payload', 'availableSpaceX', 'availableSpaceY', 'availableSpaceZ');
  await fill(page, { ...TYPE, model, payload: 1.5 });
  await t(page, 'submit').click();
  await errors(page, 'payload');                                        // whole numbers only
  await fill(page, { payload: 700 });
  await shot(page, '12b-add');
  await t(page, 'submit').click();
  await expect(page).toHaveURL(/\/staff\/vehicles$/);
  expect(await find(api, plate)).toMatchObject({ ...TYPE, model });
});

test('editing and deleting a car', async ({ page, api }) => {
  const car = await create(api);
  await signIn(page, 'employee');
  await page.goto('/staff/vehicles');
  await t(page, 'filter-registrationNumber').fill(car.registrationNumber);
  await t(row(page, car.id), 'edit').click();
  const dialog = t(page, 'dialog');
  await expect(t(dialog, 'field-availableSpaceY')).toHaveValue('22');
  await shot(page, '12b-edit');
  await fill(dialog, { registrationNumber: '' });
  await t(dialog, 'submit').click();
  await errors(dialog, 'registrationNumber');
  await fill(dialog, { registrationNumber: car.registrationNumber, availableSpaceZ: 44 });
  await t(dialog, 'submit').click();
  await expect(dialog).toHaveCount(0);
  expect(await find(api, car.registrationNumber)).toEqual({ ...car, availableSpaceZ: 44 });
  await t(row(page, car.id), 'delete').click();
  await t(dialog, 'submit').click();
  await expect(row(page, car.id)).toHaveCount(0);
  expect(await find(api, car.registrationNumber)).toBeUndefined();
});

test('on a phone the whole edit button is visible', async ({ page }) => {
  await page.route('**/api/Employees/Vehicles/Page*', async (route) => {
    const response = await route.fetch();
    const body = await response.json();
    // long names and a plate, whatever the database holds
    Object.assign(body.pageCollection[0], { firstName: 'Maksymilian', lastName: 'Andrzejewski', vehicle: { registrationNumber: 'WWW4000PL', brand: 'Skoda', model: 'Octavia' } });
    await route.fulfill({ response, json: body });
  });
  await signIn(page, 'employee');
  await page.setViewportSize({ width: 393, height: 852 });
  await page.goto('/staff/vehicles/assign');
  const first = t(page, 'row').first();
  await expect(first).toContainText('Maksymilian Andrzejewski');
  await shot(page, '12b-assign-phone');
  // the table scrolls sideways inside its wrapper, so toBeVisible() passes even when the button is cut off
  const { button, wrapper } = await t(first, 'edit').evaluate((e) => ({
    button: e.getBoundingClientRect().right, wrapper: e.closest('.table-responsive').getBoundingClientRect().right,
  }));
  expect(button).toBeLessThanOrEqual(wrapper);
  expect(wrapper).toBeLessThanOrEqual(393);
});

test('giving a courier a car and taking it back', async ({ page, api }) => {
  const car = await create(api);
  const office = await api('employee');
  const courier = async () => (await office.rows('Employees/Vehicles/Page')).find((e) => e.id === one.id);
  const one = (await office.rows('Employees/Vehicles/Page')).slice(0, 30).at(-1);
  const open = async () => {
    await page.goto('/staff/vehicles/assign');
    await t(row(page, one.id), 'edit').click();
    await expect(t(page, 'dialog')).toBeVisible();
  };
  const dialog = t(page, 'dialog');
  await signIn(page, 'employee');
  await open();
  await expect(t(dialog, 'field-hasVehicle')).not.toBeChecked();
  await expect(t(dialog, 'option')).toHaveCount(0);
  await t(dialog, 'field-hasVehicle').check();
  await t(dialog, 'submit').click();
  await expect(t(dialog, 'message-error')).toBeVisible();              // nothing chosen yet
  await expect(t(dialog, 'option').first()).toBeVisible();
  await t(dialog, 'page-size').selectOption('100');
  await dialog.locator(`[data-testid="option"][data-id="${car.id}"]`).click();
  await shot(page, '12b-assign');
  await t(dialog, 'submit').click();
  await expect(dialog).toHaveCount(0);
  await expect(t(row(page, one.id), 'cell-registrationNumber')).toHaveText(car.registrationNumber);
  expect((await courier()).vehicle.id).toBe(car.id);

  await page.goto('/staff/employees/vehicles');
  await t(row(page, one.id), 'details').click();
  await expect(t(dialog, 'value-availableSpaceY')).toHaveText('22');
  await t(dialog, 'cancel').click();

  await open();                                                         // saving without a change keeps the car
  await expect(t(dialog, 'field-hasVehicle')).toBeChecked();
  await t(dialog, 'submit').click();
  await expect(dialog).toHaveCount(0);
  expect((await courier()).vehicle?.id).toBe(car.id);

  await open();
  await t(dialog, 'field-hasVehicle').uncheck();
  await t(dialog, 'submit').click();
  await expect(dialog).toHaveCount(0);
  expect((await courier()).vehicle).toBeNull();
});

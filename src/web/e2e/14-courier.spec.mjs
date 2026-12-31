import { expect, parcel, row, shot, signIn, t, test } from './kit.mjs';

const give = async (api) => {                                           // courier is employee 1
  const office = await api('employee');
  await office.send('POST', 'Packages/Register', parcel());
  const id = Math.max(...(await office.rows('Packages/Employee/Page')).map((p) => p.id));
  await office.send('POST', 'Packages/Assign/' + id, 1);
  return id;
};

test('profile is read-only', async ({ page, api }) => {
  const me = await (await api('courier')).get('Employees/LoggedCourierData');
  await signIn(page, 'courier');
  await page.goto('/staff/profile');
  await expect(t(page, 'value-lastName')).toHaveText(me.lastName);
  await expect(t(page, 'value-salary')).toContainText(String(Math.trunc(me.salary)));
  await expect(page.locator('main input, main textarea, main select')).toHaveCount(0);
  await shot(page, '14-profile');
});

test('delivered and notice left take the package off the list', async ({ page, api }) => {
  const [first, second] = [await give(api), await give(api)];
  const office = await api('employee');
  await signIn(page, 'courier');
  await page.goto('/staff/tasks');
  await t(page, 'page-size').selectOption('100');
  await expect(row(page, first)).toContainText('Piotrkowska');
  await shot(page, '14-tasks');
  await t(row(page, first), 'delivered').click();
  await expect(row(page, first)).toHaveCount(0);
  await expect(row(page, second)).toBeVisible();
  await t(row(page, second), 'notice-left').click();
  await expect(row(page, second)).toHaveCount(0);
  expect((await office.get('Packages/' + first)).status).toBe('Delivered');
  expect((await office.get('Packages/' + second)).status).toBe('NoticeLeft');
});

test('the courier sees only his own packages and can search them', async ({ page, api }) => {
  const id = await give(api);
  const mine = await (await api('courier')).rows('Packages/LoggedEmployee/Page');
  await signIn(page, 'courier');
  await page.goto('/staff/tasks');
  await expect(t(page, 'row')).toHaveCount(Math.min(mine.length, 30));
  await t(page, 'filter-id').fill(String(id));
  await expect(t(page, 'row')).toHaveCount(mine.filter((p) => String(p.id).startsWith(String(id))).length);
  await expect(t(page, 'filter-employeeId')).toHaveCount(0);
});

test('a refused action is reported', async ({ page, api }) => {
  const id = await give(api);
  const office = await api('employee');
  await signIn(page, 'courier');
  await page.goto('/staff/tasks');
  await expect(row(page, id)).toBeVisible();
  await office.send('POST', 'Packages/MarkAsDelivered', id);            // the office was faster
  await t(row(page, id), 'delivered').click();
  await expect(t(page, 'message-error')).toBeVisible();
});

test('the map is a placeholder', async ({ page }) => {
  await signIn(page, 'courier');
  await page.goto('/staff/map');
  await expect(t(page, 'map-placeholder')).toBeVisible();
  await shot(page, '14-map');
});

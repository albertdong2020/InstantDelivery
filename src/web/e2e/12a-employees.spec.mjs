import { errors, expect, fill, letters, row, shot, signIn, t, test } from './kit.mjs';

const person = (over = {}) => ({
  firstName: 'Zenon', lastName: 'Q' + letters(), gender: 'Male', role: 'Courier', email: 'z@example.pl', phoneNumber: '600700800', pesel: '90051700000',
  salary: 4321.5, dateOfBirth: '1990-05-17T00:00:00', hireDate: '2020-02-03T00:00:00', comments: 'uwagi', ...over,
});
const find = async (api, lastName) => (await (await api('employee')).rows('Employees/Page', 'LastName=' + lastName))[0];
const create = async (api, over) => {
  const one = person(over);
  await (await api('employee')).send('POST', 'Employees', one);
  return find(api, one.lastName);
};

test('employee list: filter, sort, pages', async ({ page, api }) => {
  const office = await api('employee');
  // the API leaves out employees without an account AFTER cutting the page, so a page can be shorter than 30
  const ask = (i, query = '') => office.get(`Employees/Page?PageSize=30&PageIndex=${i}${query}`).then((a) => a.pageCollection);
  const [first, second] = [await ask(1), await ask(2)];
  await signIn(page, 'employee');
  await page.goto('/staff/employees');
  await expect(row(page, first.at(-1).id)).toBeVisible();
  await expect(t(page, 'row')).toHaveCount(first.length);
  await shot(page, '12a-employees');
  await t(page, 'page-next').click();
  await expect(row(page, second[0].id)).toBeVisible();
  await expect(t(page, 'page-current')).toHaveText('2');

  const prefix = first[0].lastName.slice(0, 3);
  await t(page, 'filter-lastName').pressSequentially(prefix);
  await expect(t(page, 'page-current')).toHaveText('1');
  await expect(t(page, 'row')).toHaveCount((await ask(1, '&LastName=' + encodeURIComponent(prefix))).length);
  for (const name of await t(page, 'cell-lastName').allTextContents()) expect(name.startsWith(prefix)).toBe(true);
  await t(page, 'filter-firstName').fill(first[0].firstName);
  await expect(row(page, first[0].id)).toBeVisible();
  await expect(t(page, 'row')).toHaveCount((await ask(1, `&LastName=${encodeURIComponent(prefix)}&FirstName=${encodeURIComponent(first[0].firstName)}`)).length);
  await t(page, 'filter-lastName').fill('');
  await t(page, 'filter-firstName').fill('');
  await expect(row(page, first.at(-1).id)).toBeVisible();

  const [low] = await ask(1, '&SortProperty=LastName&SortDirection=Ascending');
  const [high] = await ask(1, '&SortProperty=LastName&SortDirection=Descending');
  await t(page, 'sort-LastName').click();
  await expect(t(page, 'cell-lastName').first()).toHaveText(low.lastName);
  await t(page, 'sort-LastName').click();
  await expect(t(page, 'cell-lastName').first()).toHaveText(high.lastName);
});

test('adding an employee; the e-mail address is required now', async ({ page, api }) => {
  const one = person();
  let sent = 0;
  page.on('request', (r) => { if (r.method() === 'POST' && /\/api\/Employees$/.test(r.url())) sent++; });
  await signIn(page, 'employee');
  await page.goto('/staff/employees/new');
  await t(page, 'submit').click();
  await errors(page, 'firstName', 'lastName', 'role', 'email');
  await shot(page, '12a-add-errors');
  await fill(page, { firstName: 'zenon', lastName: one.lastName + '1', email: 'nic', motherName: 'anna' });
  await t(page, 'field-role').selectOption('Courier');
  await t(page, 'submit').click();
  await errors(page, 'firstName', 'lastName', 'email', 'motherName');
  await expect(t(page, 'error-role')).toHaveCount(0);
  expect(sent).toBe(0);
  await fill(page, {
    firstName: one.firstName, lastName: one.lastName, email: one.email, motherName: 'Anna', phoneNumber: one.phoneNumber, pesel: one.pesel, salary: 4321.5,
    dateOfBirth: '1990-05-17', hireDate: '2020-02-03', comments: one.comments,
  });
  await t(page, 'field-gender-Female').check();
  await t(page, 'submit').click();
  await expect(page).toHaveURL(/\/staff\/employees$/);
  expect(await find(api, one.lastName)).toMatchObject({ ...one, gender: 'Female' });
  await t(page, 'filter-lastName').fill(one.lastName);
  await expect(t(page, 'row')).toHaveCount(1);
});

test('fields left empty do not stop a new employee', async ({ page, api }) => {
  const one = person();
  await signIn(page, 'employee');
  await page.goto('/staff/employees/new');
  await fill(page, { firstName: one.firstName, lastName: one.lastName, email: one.email });
  await t(page, 'field-role').selectOption('AdministrativeEmployee');
  await t(page, 'submit').click();
  await expect(page).toHaveURL(/\/staff\/employees$/);
  expect(await find(api, one.lastName)).toMatchObject({ role: 'AdministrativeEmployee', dateOfBirth: null, hireDate: null, salary: 0 });
});

test('editing changes only what was edited', async ({ page, api }) => {
  const one = await create(api);
  await signIn(page, 'employee');
  await page.goto('/staff/employees');
  await t(page, 'filter-lastName').fill(one.lastName);
  await t(row(page, one.id), 'edit').click();
  const dialog = t(page, 'dialog');
  await expect(t(dialog, 'field-firstName')).toHaveValue('Zenon');
  await expect(t(dialog, 'field-dateOfBirth')).toHaveValue('1990-05-17'); // not a day earlier: the browser is in Toronto
  await shot(page, '12a-edit');
  await fill(dialog, { firstName: 'Adam' });
  await t(dialog, 'cancel').click();
  await expect(dialog).toHaveCount(0);
  await expect(t(row(page, one.id), 'cell-firstName')).toHaveText('Zenon');
  await t(row(page, one.id), 'edit').click();
  await expect(t(dialog, 'field-firstName')).toHaveValue('Zenon');     // nothing left over from the cancelled edit
  await fill(dialog, { firstName: 'Adam', salary: 5000 });
  await t(dialog, 'submit').click();
  await expect(dialog).toHaveCount(0);
  await expect(t(row(page, one.id), 'cell-firstName')).toHaveText('Adam');
  // PUT replaces the whole employee: the fields this dialog does not show must survive
  expect(await find(api, one.lastName)).toEqual({ ...one, firstName: 'Adam', salary: 5000 });
});

test('a failed save keeps the dialog open', async ({ page, api }) => {
  const one = await create(api);
  await signIn(page, 'employee');
  await page.goto('/staff/employees');
  await t(page, 'filter-lastName').fill(one.lastName);
  await t(row(page, one.id), 'edit').click();
  await page.route('**/api/Employees', (route) => (route.request().method() === 'PUT' ? route.fulfill({ status: 500 }) : route.fallback()));
  await t(t(page, 'dialog'), 'submit').click();
  await expect(t(t(page, 'dialog'), 'message-error')).toBeVisible();
});

test('deleting asks first', async ({ page, api }) => {
  const one = await create(api);
  await signIn(page, 'employee');
  await page.goto('/staff/employees');
  await t(page, 'filter-lastName').fill(one.lastName);
  await t(row(page, one.id), 'delete').click();
  await shot(page, '12a-delete');
  await t(t(page, 'dialog'), 'cancel').click();
  await expect(row(page, one.id)).toBeVisible();
  expect(await find(api, one.lastName)).toBeTruthy();
  await t(row(page, one.id), 'delete').click();
  await t(t(page, 'dialog'), 'submit').click();
  await expect(row(page, one.id)).toHaveCount(0);
  expect(await find(api, one.lastName)).toBeUndefined();
});

test('packages of each courier', async ({ page, api }) => {
  const all = await (await api('employee')).rows('Employees/Packages/Page');
  const one = all.slice(0, 30).find((e) => e.packages.length > 0);
  await signIn(page, 'employee');
  await page.goto('/staff/employees/packages');
  await expect(t(row(page, one.id), 'cell-packagesCount')).toHaveText(String(one.packages.length));
  await t(row(page, one.id), 'expand').click();
  await expect(t(page, 'detail-row')).toHaveCount(one.packages.length);
  await expect(t(page, 'detail-row').first()).toContainText(String(one.packages[0].id));
  await shot(page, '12a-employee-packages');
});

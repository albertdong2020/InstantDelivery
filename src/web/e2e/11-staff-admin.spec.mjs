import { errors, expect, fill, shot, signIn, t, test } from './kit.mjs';

const MENU = {
  admin: ['users', 'password'],
  employee: ['employees', 'employees-new', 'employees-packages', 'employees-vehicles', 'vehicles', 'vehicles-new', 'vehicles-assign',
    'packages', 'packages-new', 'statistics-finance', 'statistics-general', 'password'],
  courier: ['profile', 'tasks', 'map', 'password'],
};
const login = async (page, user, password = `${user}123`) => {
  await fill(page, { username: user, password });
  await t(page, 'submit').click();
};
const menu = (page) => page.locator('[data-testid^="nav-"]').evaluateAll((all) => all.map((e) => e.dataset.testid.slice(4)).sort());

for (const [user, items] of Object.entries(MENU)) {
  test(`menu of ${user}`, async ({ page }) => {
    await page.goto('/staff/login');
    await login(page, user);
    await expect(t(page, 'logout')).toBeVisible();
    await expect.poll(() => menu(page)).toEqual([...items].sort());
    await shot(page, `11-home-${user}`);
    await page.reload();
    await expect.poll(() => menu(page)).toEqual([...items].sort());
    await t(page, 'logout').click();
    await expect(page).toHaveURL(/\/staff\/login$/);
    await page.goto('/staff');
    await expect(page).toHaveURL(/\/staff\/login$/);
  });
}

test('login problems', async ({ page }) => {
  await page.goto('/staff/login');
  await t(page, 'submit').click();
  await expect(t(page, 'message-error')).toBeVisible();
  await shot(page, '11-login');
  await login(page, 'admin', 'wrong');
  await expect(t(page, 'message-error')).toBeVisible();
  await login(page, 'customer');                                       // right password, wrong door
  await expect(t(page, 'message-error')).toBeVisible();
  await expect(page).toHaveURL(/\/staff\/login$/);
  await expect.poll(async () => (await page.request.get('/api/Account/Roles')).status()).toBe(401);
});

test('a page of another role leads home', async ({ page }) => {
  await signIn(page, 'courier');
  await page.goto('/staff/users');
  await expect(page).toHaveURL(/\/staff\/?$/);
  await expect(t(page, 'row')).toHaveCount(0);
  await expect(t(page, 'nav-tasks')).toBeVisible();
});

test('user list: pages and sorting', async ({ page, api }) => {
  const admin = await api('admin');
  const names = (await admin.rows('Users/Page', 'SortProperty=UserName&SortDirection=Ascending')).map((u) => u.userName);
  await signIn(page, 'admin');
  await page.goto('/staff/users');
  await expect(t(page, 'row')).toHaveCount(30);
  await expect(t(page, 'page-count')).toHaveText(String(Math.ceil(names.length / 30)));
  await t(page, 'sort-UserName').click();
  await expect(t(page, 'cell-userName').first()).toHaveText(names[0]);
  await shot(page, '11-users');
  await t(page, 'page-next').click();
  await expect(t(page, 'page-current')).toHaveText('2');
  await expect(t(page, 'cell-userName').first()).toHaveText(names[30]);
  await t(page, 'sort-UserName').click();                              // other direction, back to page 1
  await expect(t(page, 'cell-userName').first()).toHaveText(names.at(-1));
  await expect(t(page, 'page-current')).toHaveText('1');
  await t(page, 'page-size').selectOption('10');
  await expect(t(page, 'row')).toHaveCount(10);
});

test('changing a role counts from the next login', async ({ page, api }) => {
  const admin = await api('admin');
  const role = async () => (await admin.rows('Users/Page')).find((u) => u.userName === 'courier').role;
  const edit = async () => {
    await page.goto('/staff/users');
    await t(page, 'page-size').selectOption('100');
    await page.locator('[data-testid="row"][data-id="courier"]').getByTestId('edit').click();
    await expect(t(page, 'dialog')).toBeVisible();
  };
  await signIn(page, 'admin');
  try {
    await edit();
    await expect(t(page, 'field-role')).toHaveValue('Courier');
    await shot(page, '11-role');
    await t(page, 'field-role').selectOption('AdministrativeEmployee');
    await t(page, 'cancel').click();
    await expect(t(page, 'dialog')).toHaveCount(0);
    expect(await role()).toBe('Courier');
    await edit();
    await t(page, 'field-role').selectOption('AdministrativeEmployee');
    await t(page, 'submit').click();
    await expect(t(page, 'dialog')).toHaveCount(0);
    expect(await role()).toBe('AdministrativeEmployee');
    await t(page, 'logout').click();
    await login(page, 'courier');
    await expect(t(page, 'nav-employees')).toBeVisible();
  } finally {
    await admin.send('POST', 'Users/ChangeRole/courier', 1);
  }
});

test('password change', async ({ page, api }) => {
  await signIn(page, 'courier');
  await page.goto('/staff/password');
  await fill(page, { currentPassword: 'courier123', newPassword: 'abc', confirmNewPassword: 'abc' });
  await t(page, 'submit').click();
  await errors(page, 'newPassword');
  await shot(page, '11-password');
  await t(page, 'cancel').click();                                     // did nothing in the old program
  await expect(t(page, 'field-currentPassword')).toHaveValue('');
  await expect(t(page, 'error-newPassword')).toHaveCount(0);
  await fill(page, { currentPassword: 'courier123', newPassword: 'changed123', confirmNewPassword: 'changed123' });
  await t(page, 'submit').click();
  await expect(t(page, 'message-success')).toBeVisible();
  await t(page, 'logout').click();
  await login(page, 'courier', 'changed123');
  await expect(t(page, 'nav-tasks')).toBeVisible();
  const back = await page.request.post('/api/Account/ChangePassword', { data: { currentPassword: 'changed123', newPassword: 'courier123', confirmNewPassword: 'courier123' } });
  expect(back.ok()).toBe(true);
});

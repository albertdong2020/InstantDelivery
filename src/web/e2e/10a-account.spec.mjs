import { errors, expect, fill, newCustomer, shot, signIn, t, test, unique } from './kit.mjs';

const login = async (page, username, password) => {
  await fill(page, { username, password });
  await t(page, 'submit').click();
};

test('without a login every portal page leads to the login page', async ({ page }) => {
  for (const path of ['', '/packages', '/profile']) {
    await page.goto('/portal' + path);
    await expect(page).toHaveURL(/\/portal\/login$/);
  }
});

test('login survives a reload and ends with logout', async ({ page }) => {
  await page.goto('/portal/login');
  await shot(page, '10a-login');
  await login(page, 'customer', 'wrong');
  await expect(t(page, 'message-error')).toBeVisible();
  await expect(page).toHaveURL(/\/portal\/login$/);
  await login(page, 'customer', 'customer123');
  await expect(page).toHaveURL(/\/portal\/packages$/);
  await page.reload();
  await expect(t(page, 'logout')).toBeVisible();
  await expect(page).toHaveURL(/\/portal\/packages$/);
  expect(await page.evaluate(() => localStorage.length + sessionStorage.length)).toBe(0);
  await t(page, 'logout').click();
  await expect(page).toHaveURL(/\/portal\/login$/);
  await page.goto('/portal/profile');
  await expect(page).toHaveURL(/\/portal\/login$/);
});

test('staff cannot use the customer portal, and are not left logged in', async ({ page }) => {
  await page.goto('/portal/login');
  await login(page, 'employee', 'employee123');
  await expect(t(page, 'message-error')).toBeVisible();
  await expect(page).toHaveURL(/\/portal\/login$/);
  await expect.poll(async () => (await page.request.get('/api/Account/Roles')).status()).toBe(401);
});

test('an expired login leads back to the login page', async ({ page }) => {
  await signIn(page, 'customer');
  await page.goto('/portal/packages');
  await expect(t(page, 'nav-profile')).toBeVisible();
  await page.waitForLoadState('networkidle');                           // or the list, still loading, is the first to notice
  await page.context().clearCookies();
  await t(page, 'nav-profile').click();
  await expect(page).toHaveURL(/\/portal\/login$/);
});

test('sign up, log in, see the profile', async ({ page }) => {
  await page.goto('/portal/login');
  await t(page, 'link-signup').click();
  await expect(page).toHaveURL(/\/portal\/signup$/);
  await t(page, 'submit').click();
  await errors(page, 'userName', 'firstName', 'lastName', 'email', 'password', 'confirmPassword');
  await shot(page, '10a-signup-errors');

  const userName = unique();
  await fill(page, {
    userName: 'customer', firstName: 'Zofia', lastName: 'Nowa', email: 'z@example.pl', phoneNumber: '600700800',
    password: 'secret123', confirmPassword: 'secret124', street: 'Prosta', number: '7', postalCode: '00-001', city: 'Radom', state: 'mazowieckie', country: 'Polska',
  });
  await t(page, 'field-gender-Female').check();
  await t(page, 'submit').click();
  await errors(page, 'confirmPassword');
  await fill(page, { password: 'abc', confirmPassword: 'abc' });
  await t(page, 'submit').click();
  await errors(page, 'password');
  await fill(page, { password: 'secret123', confirmPassword: 'secret123' });
  await t(page, 'submit').click();
  await expect(t(page, 'message-error')).toBeVisible();              // the name is taken
  await fill(page, { userName });
  await t(page, 'submit').click();
  await expect(page).toHaveURL(/\/portal\/account-created$/);
  await t(page, 'link-login').click();
  await login(page, userName, 'secret123');
  await expect(page).toHaveURL(/\/portal\/packages$/);

  const profile = await (await page.request.get('/api/Customers/Profile')).json();
  expect(profile).toMatchObject({ firstName: 'Zofia', lastName: 'Nowa', gender: 'Female', dateOfBirth: null, phoneNumber: '600700800' });
  expect(profile.address).toEqual({ street: 'Prosta', number: '7', postalCode: '00-001', city: 'Radom', state: 'mazowieckie', country: 'Polska' });
});

test('profile changes are saved', async ({ page, api }) => {
  await signIn(page, await newCustomer(api));
  await page.goto('/portal/profile');
  const form = t(page, 'form-profile');
  await expect(t(form, 'field-firstName')).toHaveValue('Zofia');
  await expect(t(page, 'rank')).not.toBeEmpty();
  await shot(page, '10a-profile');
  await fill(form, { lastName: '' });
  await t(form, 'submit').click();
  await errors(form, 'lastName');
  await fill(form, { lastName: 'Zmieniona', city: 'Lublin', phoneNumber: '111222333' });
  await t(form, 'submit').click();
  await expect(t(form, 'message-success')).toBeVisible();
  await page.reload();
  await expect(t(form, 'field-lastName')).toHaveValue('Zmieniona');
  await expect(t(form, 'field-city')).toHaveValue('Lublin');
  await expect(t(form, 'field-street')).toHaveValue('Piotrkowska');  // what was not touched stays
});

test('password change', async ({ page, api }) => {
  const user = await newCustomer(api);
  await signIn(page, user);
  await page.goto('/portal/profile');
  const form = t(page, 'form-password');
  await t(form, 'submit').click();
  await errors(form, 'currentPassword', 'newPassword', 'confirmNewPassword');
  await fill(form, { currentPassword: 'secret123', newPassword: 'changed123', confirmNewPassword: 'changed124' });
  await t(form, 'submit').click();
  await errors(form, 'confirmNewPassword');
  await fill(form, { currentPassword: 'wrong123', confirmNewPassword: 'changed123' });
  await t(form, 'submit').click();
  await expect(t(form, 'message-error')).toBeVisible();              // the API answers 500 (known bug 6)
  await fill(form, { currentPassword: 'secret123', newPassword: 'changed123', confirmNewPassword: 'changed123' });
  await t(form, 'submit').click();
  await expect(t(form, 'message-success')).toBeVisible();
  await expect(t(form, 'message-error')).toHaveCount(0);
  await t(page, 'logout').click();
  await login(page, user, 'secret123');
  await expect(t(page, 'message-error')).toBeVisible();
  await login(page, user, 'changed123');
  await expect(page).toHaveURL(/\/portal\/packages$/);
});

import { ADDRESS, errors, expect, fill, newCustomer, parcel, row, shot, signIn, t, test } from './kit.mjs';

const TO = { recipient: 'Jan Odbiorca', ...ADDRESS };
const SIZE = { length: 40, width: 30, height: 20, weight: 5 };

test('sending a package in three steps', async ({ page, api }) => {
  await signIn(page, await newCustomer(api));
  await page.goto('/portal/packages');
  await expect(t(page, 'row')).toHaveCount(0);
  await t(page, 'nav-send').click();
  await expect(page).toHaveURL(/\/portal\/send\/address$/);
  await expect(t(page, 'sender')).toContainText('Zofia Testowa');
  await t(page, 'submit').click();
  await errors(page, 'recipient', 'street', 'number', 'postalCode', 'city', 'country');
  await expect(t(page, 'error-state')).toHaveCount(0);                // optional
  await fill(page, TO);
  await shot(page, '10b-send-1');
  await t(page, 'submit').click();

  await expect(page).toHaveURL(/\/portal\/send\/dimensions$/);
  await t(page, 'submit').click();
  await errors(page, 'length', 'width', 'height', 'weight');
  await fill(page, { ...SIZE, length: 251 });
  await t(page, 'submit').click();
  await errors(page, 'length');
  await page.goBack();                                                 // the address is still there
  await expect(t(page, 'field-recipient')).toHaveValue('Jan Odbiorca');
  await t(page, 'submit').click();
  await fill(page, SIZE);
  await shot(page, '10b-send-2');
  await t(page, 'submit').click();

  await expect(page).toHaveURL(/\/portal\/send\/summary$/);
  await expect(t(page, 'summary-cost')).toHaveText(/9[.,]00/);
  await expect(t(page, 'summary-recipient')).toContainText('Jan Odbiorca');
  await expect(t(page, 'summary-recipient')).toContainText('Radom');
  await shot(page, '10b-send-3');
  await t(page, 'submit').click();

  await expect(page).toHaveURL(/\/portal\/packages$/);
  await expect(t(page, 'row')).toHaveCount(1);
  const [saved] = (await (await page.request.get('/api/Customers/Packages/Page?PageSize=10&PageIndex=1')).json()).pageCollection;
  expect(saved).toMatchObject({ ...SIZE, cost: 9, status: 'AtClientsLocation', sender: 'Zofia Testowa', recipient: 'Jan Odbiorca', shippingAddress: ADDRESS });
  await expect(t(row(page, saved.id), 'cell-status')).toHaveText(saved.statusDescription);

  await t(page, 'nav-send').click();                                   // the next one starts empty
  await expect(t(page, 'field-recipient')).toHaveValue('');
});

test('the summary cannot be opened without the steps before it', async ({ page }) => {
  await signIn(page, 'customer');
  for (const step of ['summary', 'dimensions']) {
    await page.goto('/portal/send/' + step);
    await expect(page).toHaveURL(/\/portal\/send\/address$/);
  }
});

test('a refused package is reported and stays on the summary', async ({ page, api }) => {
  await signIn(page, await newCustomer(api));
  await page.goto('/portal/send/address');
  await fill(page, TO);
  await t(page, 'submit').click();
  await fill(page, SIZE);
  await t(page, 'submit').click();
  await page.route('**/api/Customers/SendPackage', (route) => route.fulfill({ status: 500 }));
  await t(page, 'submit').click();
  await expect(t(page, 'message-error')).toBeVisible();
  await expect(page).toHaveURL(/\/portal\/send\/summary$/);
});

test('package list: newest first, 20 a page', async ({ page, api }) => {
  const user = await newCustomer(api);
  const customer = await api(user);
  for (let i = 1; i <= 21; i++) await customer.send('POST', 'Customers/SendPackage', parcel({ weight: i }));
  await signIn(page, user);
  await page.goto('/portal/packages');
  await expect(t(page, 'row')).toHaveCount(20);
  await expect(t(page, 'cell-weight').first()).toContainText('21');
  await expect(t(page, 'page-count')).toHaveText('2');
  await expect(t(page, 'page-prev')).toBeDisabled();
  await shot(page, '10b-packages');
  await t(page, 'page-next').click();
  await expect(t(page, 'row')).toHaveCount(1);
  await expect(t(page, 'cell-weight').first()).toContainText('1');
  await expect(t(page, 'page-current')).toHaveText('2');
  await expect(t(page, 'page-next')).toBeDisabled();
});

test('statistics of this week and this year', async ({ page, api }) => {
  const user = await newCustomer(api);
  const customer = await api(user);
  for (let i = 0; i < 3; i++) await customer.send('POST', 'Customers/SendPackage', parcel());
  const answer = await customer.get('Customers/Packages/Statistics'); // the server knows what day it is, not this test
  const [{ day }] = answer.weekStatistics;
  const [{ month }] = answer.monthStatistics;
  await signIn(page, user);
  await page.goto('/portal/statistics');
  await expect(t(page, `stat-day-${day}`)).toHaveText('3');           // Sunday (0) counts too: the old page lost it
  await expect(t(page, `stat-month-${month}`)).toHaveText('3');
  await expect(t(page, `stat-day-${(day + 1) % 7}`)).toHaveText('0');
  await expect(page.locator('[data-testid^="stat-day-"]')).toHaveCount(7);
  await expect(page.locator('[data-testid^="stat-month-"]')).toHaveCount(12);
  await shot(page, '10b-statistics');
});

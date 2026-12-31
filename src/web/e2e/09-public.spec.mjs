import { ADDRESS, errors, expect, fill, newCustomer, parcel, shot, t, test } from './kit.mjs';

test('home page leads to every public page', async ({ page }) => {
  await page.goto('/');
  await shot(page, '09-home');
  await t(page, 'nav-about').click();
  await expect(page).toHaveURL(/\/about$/);
  await shot(page, '09-about');
  await t(page, 'nav-home').click();
  await expect(page).toHaveURL(/\/$/);
  await t(page, 'link-cost').click();
  await expect(page).toHaveURL(/\/cost$/);
  await t(page, 'nav-portal').click();
  await expect(page).toHaveURL(/\/portal/);
});

test('cost comes from the API', async ({ page }) => {
  await page.goto('/cost');
  await expect(t(page, 'cost-result')).toHaveCount(0);
  await fill(page, { weight: 5, length: 40, width: 30, height: 20 });
  await t(page, 'submit').click();
  await expect(t(page, 'cost-result')).toHaveText(/9[.,]00/);
  await shot(page, '09-cost');
  await fill(page, { weight: 2.5, length: 100 }); // 100*30*20/20000*2.5, no surcharge over 50 cm
  await t(page, 'submit').click();
  await expect(t(page, 'cost-result')).toHaveText(/7[.,]50/);
});

test('empty and out-of-range sizes are refused before asking the API', async ({ page }) => {
  let asked = 0;
  page.on('request', (r) => { if (/Packages\/Cost/i.test(r.url())) asked++; });
  await page.goto('/cost');
  await t(page, 'submit').click();
  await errors(page, 'weight', 'length', 'width', 'height');
  await shot(page, '09-cost-errors');
  await fill(page, { weight: 151, length: 251, width: 101, height: 0 });
  await t(page, 'submit').click();
  await errors(page, 'weight', 'length', 'width', 'height');
  await fill(page, { weight: 150, length: 250, width: 100, height: 1 });
  await t(page, 'submit').click();
  await expect(t(page, 'cost-result')).toBeVisible();
  await expect(t(page, 'error-weight')).toHaveCount(0);
  expect(asked).toBe(1);
});

test('a failing API is reported, not hidden', async ({ page }) => {
  await page.route('**/api/Packages/Cost*', (route) => route.fulfill({ status: 500 }));
  await page.goto('/cost');
  await fill(page, { weight: 5, length: 40, width: 30, height: 20 });
  await t(page, 'submit').click();
  await expect(t(page, 'message-error')).toBeVisible();
  await expect(t(page, 'cost-result')).toHaveCount(0);
});

test('tracking shows the history, newest first', async ({ page, api }) => {
  const customer = await api(await newCustomer(api));
  await customer.send('POST', 'Customers/SendPackage', parcel());
  const [{ id }] = await customer.rows('Customers/Packages/Page');
  await (await api('employee')).send('POST', `Packages/${id}/CheckIn`);
  await page.goto('/');
  await fill(page, { packageId: id });
  await t(page, 'track-submit').click();
  await expect(page).toHaveURL(new RegExp(`/track/${id}$`));
  await expect(t(page, 'row')).toHaveCount(2);
  const events = t(page, 'cell-eventType');
  await expect(events.nth(0)).toHaveText(/magazyn|warehouse/i);       // the two languages of batches 9-14 and 15
  await expect(events.nth(1)).toHaveText(/nadawc|sender/i);
  await expect(t(page, 'cell-date').first()).toHaveText(/\d{1,2}[:.]\d{2}/);
  await shot(page, '09-track');
});

test('an unknown package number gets an answer', async ({ page }) => {
  await page.goto('/track/999999'); // the old site answered with a 500 page
  await expect(t(page, 'message-error')).toBeVisible();
  await expect(t(page, 'row')).toHaveCount(0);
  await shot(page, '09-track-unknown');
});

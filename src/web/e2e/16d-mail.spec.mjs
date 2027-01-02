import { expect, fill, letters, parcel, row, shot, signIn, t, test, unique } from './kit.mjs';
import { startSmtp } from './smtp.mjs';

// The API sends to 127.0.0.1:2525. No server there = the mail fails; withMail() = it arrives.
async function withMail(work) {
  const smtp = await startSmtp();
  try { return await work(smtp.mails); } finally { await smtp.close(); }
}
const person = () => ({ firstName: 'Zenon', lastName: 'M' + letters(), email: 'z@example.com' });
const passwordIn = (mail) => mail.body.match(/Hasło: <strong>([^<]+)<\/strong>/)[1];
const userOf = (one) => (one.firstName + one.lastName).toLowerCase();

async function canLogIn(api, username, password) {
  const { context } = await api();
  return (await context.post('/api/Account/Login', { form: { username, password } })).ok();
}
async function addOnPage(page, one) {
  await page.goto('/staff/employees/new');
  await fill(page, one);
  await t(page, 'field-role').selectOption('Courier');
  await t(page, 'submit').click();
  await expect(page).toHaveURL(/\/staff\/employees$/);
}
/** An employee whose first password is known, made without the page */
async function employeeWithPassword(api, over = {}) {
  const one = person();
  const office = await api('employee');
  const password = await withMail(async (mails) => {
    await office.send('POST', 'Employees', { ...one, gender: 'Male', role: 'Courier', salary: 1 });
    return passwordIn(mails[0]);
  });
  const [saved] = await office.rows('Employees/Page', 'LastName=' + one.lastName);
  if (Object.keys(over).length) await office.send('PUT', 'Employees', { ...saved, ...over });
  return { ...one, id: saved.id, password };
}
async function openList(page, one) {
  await page.goto('/staff/employees');
  await t(page, 'filter-lastName').fill(one.lastName);
  await expect(t(page, 'row')).toHaveCount(1);
}

test('a new employee whose mail failed gets a password afterwards', async ({ page, api }) => {
  const one = person();
  await signIn(page, 'employee');
  await addOnPage(page, one);                                            // no mail server
  await expect(t(page, 'message-warning')).toBeVisible();
  await expect(t(page, 'message-error')).toHaveCount(0);
  await shot(page, '16d-added-no-mail');
  await t(page, 'filter-lastName').fill(one.lastName);
  await expect(t(page, 'row')).toHaveCount(1);

  await withMail(async (mails) => {
    await t(page, 'resend-password').click();
    await expect(t(page, 'message-warning')).toHaveCount(0);             // the old message is gone once the next action starts
    await shot(page, '16d-resend');
    await t(t(page, 'dialog'), 'submit').click();
    await expect(t(page, 'dialog')).toHaveCount(0);
    await expect(t(page, 'message-success')).toBeVisible();
    expect(mails.map((m) => m.to)).toEqual([one.email]);
    expect(await canLogIn(api, userOf(one), passwordIn(mails[0]))).toBe(true);
  });
});

test('no warning when the mail went out', async ({ page }) => {
  await signIn(page, 'employee');
  await withMail(async (mails) => {
    const one = person();
    await addOnPage(page, one);
    await t(page, 'filter-lastName').fill(one.lastName);
    await expect(t(page, 'row')).toHaveCount(1);
    await expect(t(page, 'message-warning')).toHaveCount(0);
    expect(mails).toHaveLength(1);
  });
});

test('a new password is only sent after asking, and the old one survives a failure', async ({ page, api }) => {
  const one = await employeeWithPassword(api);
  const dialog = t(page, 'dialog');
  await signIn(page, 'employee');
  await openList(page, one);
  await withMail(async (mails) => {
    await t(page, 'resend-password').click();
    await t(dialog, 'cancel').click();
    await expect(dialog).toHaveCount(0);
    expect(mails).toHaveLength(0);
  });
  await t(page, 'resend-password').click();                              // no mail server
  await t(dialog, 'submit').click();
  await expect(t(dialog, 'message-error')).toBeVisible();                // it stays open: try again, or cancel
  await expect(t(dialog, 'submit')).toBeEnabled();
  await expect(t(page, 'message-success')).toHaveCount(0);
  await shot(page, '16d-resend-failed');
  expect(await canLogIn(api, userOf(one), one.password)).toBe(true);
});

test('without an address the button is disabled', async ({ page, api }) => {
  const one = await employeeWithPassword(api, { email: null });
  await signIn(page, 'employee');
  await openList(page, one);
  await expect(t(page, 'resend-password')).toBeDisabled();
});

test('assigning a package says when the courier was not told', async ({ page, api }) => {
  const office = await api('employee');
  const one = await employeeWithPassword(api);
  const vehicleModelId = await (await office.send('POST', 'Vehicles/Models', {
    brand: 'Man', model: unique(), payload: 90000, availableSpaceX: 1, availableSpaceY: 1, availableSpaceZ: 1 })).json();
  const registrationNumber = unique();
  await office.send('POST', 'Vehicles', { registrationNumber, vehicleModelId });
  const [car] = await office.rows('Vehicles/Page', 'RegistrationNumber=' + registrationNumber);
  await office.send('POST', `Employees/ChangeVehicle?employeeId=${one.id}&vehicleId=${car.id}`);
  const assign = async () => {
    await office.send('POST', 'Packages/Register', parcel());
    const id = Math.max(...(await office.rows('Packages/Employee/Page')).map((p) => p.id));
    await page.goto('/staff/packages');
    await t(page, 'filter-id').fill(String(id));
    await t(row(page, id), 'edit').click();
    await page.locator(`[data-testid="option"][data-id="${one.id}"]`).click();
    await t(t(page, 'dialog'), 'submit').click();
    await expect(t(page, 'dialog')).toHaveCount(0);
    expect((await office.get('Packages/' + id)).status).toBe('InDelivery');
  };
  await signIn(page, 'employee');
  await assign();                                                        // no mail server
  await expect(t(page, 'message-warning')).toBeVisible();
  await expect(t(page, 'message-error')).toHaveCount(0);
  await shot(page, '16d-assigned-no-mail');
  await withMail(async (mails) => {
    await assign();
    await expect(t(page, 'message-warning')).toHaveCount(0);
    expect(mails.map((m) => m.to)).toEqual([one.email]);
  });
});

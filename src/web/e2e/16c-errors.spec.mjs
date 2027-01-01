import { expect, fill, newCustomer, shot, signIn, t, test, unique } from './kit.mjs';

// The two messages are only compared with each other: batch 15 translates them.
test('a wrong current password is told apart from a broken server', async ({ page, api }) => {
  const user = await newCustomer(api);
  await signIn(page, user);
  await page.goto('/portal/profile');
  const form = t(page, 'form-password');
  const message = t(form, 'message-error');
  await fill(form, { currentPassword: 'wrong123', newPassword: 'changed123', confirmNewPassword: 'changed123' });
  const answer = page.waitForResponse('**/api/Account/ChangePassword');
  await t(form, 'submit').click();
  expect((await answer).status()).toBe(400);
  await expect(message).toBeVisible();
  const wrongPassword = await message.textContent();
  await shot(page, '16c-wrong-password');

  for (const broken of [(route) => route.fulfill({ status: 500 }), (route) => route.abort()]) {
    await page.route('**/api/Account/ChangePassword', broken);
    await t(form, 'submit').click();
    await expect(message).toBeVisible();
    await expect(message).not.toHaveText(wrongPassword);
    await page.unroute('**/api/Account/ChangePassword', broken);
    await t(form, 'submit').click();                                     // the real answer again, so the next round starts from it
    await expect(message).toHaveText(wrongPassword);
  }
});

test('a refused sign-up says why, and can be corrected', async ({ page }) => {
  const userName = unique();
  await page.goto('/portal/signup');
  await fill(page, {
    userName: `${userName}-x`, firstName: 'Zofia', lastName: 'Nowa', email: 'z@example.pl', password: 'secret123', confirmPassword: 'secret123',
  });
  const answer = page.waitForResponse('**/api/Customers/Register');
  await t(page, 'submit').click();
  const { message } = await (await answer).json();
  expect(message).not.toContain('System.');
  await expect(t(page, 'message-error')).toHaveText(message);
  await shot(page, '16c-signup-refused');
  await fill(page, { userName });                                        // the rest of the form is still there
  await t(page, 'submit').click();
  await expect(page).toHaveURL(/\/portal\/account-created$/);
});

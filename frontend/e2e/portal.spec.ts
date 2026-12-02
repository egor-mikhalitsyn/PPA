import { test, expect, type Page } from '@playwright/test';
const password = process.env.PORTAL_E2E_PASSWORD;
test.beforeAll(() => { if (!password || !process.env.ConnectionStrings__DefaultConnection) throw new Error('Run scripts/test-frontend.ps1 with a disposable database.'); });
async function login(page: Page, user: string, pwd = password!) {
  await page.goto('/login'); await page.getByLabel('Логин', { exact: true }).fill(user); await page.getByLabel('Пароль', { exact: true }).fill(pwd);
  await page.getByRole('button', { name: 'Войти в кабинет' }).click();
}
test('partner dashboard, filters, details, foreign deal and logout', async ({ page }) => {
  await login(page, 'vpsville'); await expect(page.getByRole('heading', { name: 'Здравствуйте, VPSville' })).toBeVisible();
  await expect(page.locator('.stat strong')).toHaveText(['6', '3', '2', '33,3%']);
  await expect(page.getByRole('img', { name: 'Количество созданных сделок по месяцам' })).toBeVisible();
  await page.getByLabel('Период аналитики').selectOption('3');
  await expect(page.locator('.chart-area svg circle[tabindex]')).toHaveCount(3);
  await page.getByLabel('Период аналитики').selectOption('6');
  await page.evaluate(() => document.fonts.ready);
  await page.screenshot({ path: '../.local/reference-dashboard.png', fullPage: true });
  await page.getByRole('button', { name: 'Действия: Romashka LLC', exact: true }).click();
  await expect(page.getByRole('link', { name: 'Открыть сделку', exact: true })).toBeVisible();
  await page.keyboard.press('Escape');
  await page.getByRole('link', { name: 'Мои сделки' }).click(); await expect(page.getByText('6 записей')).toBeVisible();
  await page.getByLabel('Клиент', { exact: true }).fill('vector'); await page.getByRole('button', { name: 'Найти', exact: true }).click();
  await expect(page.getByRole('link', { name: 'Vector LLC' })).toBeVisible(); await expect(page.getByRole('link', { name: 'Romashka LLC' })).toHaveCount(0);
  await page.getByRole('link', { name: 'Vector LLC' }).click(); await expect(page.getByRole('heading', { name: 'Vector LLC' })).toBeVisible();
  await expect(page.getByText('Предложение отправлено', { exact: true }).first()).toBeVisible();
  await expect(page.locator('.pipeline [aria-current="step"]')).toContainText('Предложение отправлено');
  await page.screenshot({ path: '../.local/reference-lead.png', fullPage: true });
  await page.goto('/leads/18001'); await expect(page.getByRole('alert')).toContainText('Запись не найдена');
  await page.getByRole('button', { name: 'Меню пользователя' }).click(); await page.getByRole('button', { name: 'Выйти', exact: true }).click(); await expect(page.getByRole('heading', { name: 'Вход в кабинет' })).toBeVisible();
  await page.goto('/admin/partners'); await expect(page).toHaveURL(/\/login$/);
});
test('admin creates, edits, views leads, resets password and deactivates partner', async ({ page, browser }) => {
  await login(page, 'admin'); await expect(page.getByRole('heading', { name: 'Обзор канала', exact: true })).toBeVisible();
  await page.getByRole('link', { name: 'Партнёры', exact: true }).click();
  await page.getByRole('link', { name: 'Создать партнёра' }).click();
  await page.getByLabel('Название', { exact: true }).fill('Partner X'); await page.getByLabel('Логин', { exact: true }).fill('partner-x');
  await page.getByLabel('Partner ID в amoCRM').fill('18'); await page.getByLabel('Тег в amoCRM').fill('PARTNER_X');
  await page.getByLabel('Пароль партнёра').fill(password!); await page.getByRole('button', { name: 'Создать партнёра', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Partner X', exact: true })).toBeVisible(); const partnerPath = new URL(page.url()).pathname;
  await page.getByLabel('Название', { exact: true }).fill('Partner X updated'); await page.getByRole('button', { name: 'Сохранить изменения' }).click();
  await expect(page.getByText('Изменения сохранены.')).toBeVisible(); await page.getByRole('link', { name: 'Смотреть сделки' }).click();
  await expect(page.getByRole('link', { name: 'Orbit Systems' })).toBeVisible(); await expect(page.getByText('4 записей')).toBeVisible();
  const context = await browser.newContext({ baseURL: new URL(page.url()).origin }); const partner = await context.newPage(); await login(partner, 'partner-x');
  await expect(partner.getByRole('heading', { name: 'Здравствуйте, Partner X updated' })).toBeVisible(); await expect(partner.locator('.stat strong')).toHaveText(['4', '2', '1', '25%']);
  await partner.goto('/leads/17001'); await expect(partner.getByRole('alert')).toContainText('Запись не найдена');
  await page.goto(partnerPath); const replacement = password! + '-new'; await page.getByLabel('Новый пароль').fill(replacement);
  await page.getByRole('button', { name: 'Обновить пароль' }).click(); await expect(page.getByText('Пароль обновлён.', { exact: false })).toBeVisible();
  await partner.goto('/dashboard'); await expect(partner.getByRole('heading', { name: 'Вход в кабинет' })).toBeVisible();
  await login(partner, 'partner-x', replacement); await expect(partner.getByRole('heading', { name: 'Здравствуйте, Partner X updated' })).toBeVisible();
  await page.getByRole('button', { name: 'Деактивировать', exact: true }).click(); await page.getByRole('button', { name: 'Подтвердить отключение' }).click();
  await expect(page.getByText('Партнёр отключён.', { exact: true })).toBeVisible(); await partner.goto('/dashboard'); await expect(partner.getByRole('heading', { name: 'Вход в кабинет' })).toBeVisible();
  await page.getByRole('link', { name: 'К партнёрам' }).click();
  await page.getByRole('button', { name: 'Управление: Partner X updated', exact: true }).click();
  await page.getByRole('link', { name: 'Сделки', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Сделки · Partner X updated' })).toBeVisible();
  await context.close();
});
test('mobile login and dashboard remain usable', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 }); await login(page, 'vpsville');
  await expect(page.getByRole('heading', { name: 'Здравствуйте, VPSville' })).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  await page.screenshot({ path: '../.local/reference-mobile.png', fullPage: true });
  await page.getByRole('button', { name: 'Открыть меню' }).click();
  await expect(page.getByRole('link', { name: 'Мои сделки', exact: true })).toBeVisible();
  await page.getByRole('link', { name: 'Мои сделки', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Мои сделки', exact: true })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Закрыть навигацию' })).not.toBeVisible();
});


import { test, expect, type Page } from '@playwright/test';

const password = process.env.PORTAL_E2E_PASSWORD;
test.beforeAll(() => { if (!password || !process.env.ConnectionStrings__DefaultConnection) throw new Error('Use scripts/test-frontend.ps1 with a disposable database.'); });
async function login(page: Page, user = 'admin') {
  await page.goto('/login'); await page.getByLabel('Логин', { exact: true }).fill(user);
  await page.getByLabel('Пароль', { exact: true }).fill(password!);
  await page.getByRole('button', { name: 'Войти в кабинет' }).click();
}

test('channel overview, period, partner filters, CRM drilldown and export', async ({ page }) => {
  await login(page);
  await expect(page).toHaveURL(/\/admin\/dashboard$/);
  await expect(page.getByRole('heading', { name: 'Обзор канала', exact: true })).toBeVisible();
  await expect(page.getByText('Менеджер заносит заявки и ведёт сделки в amoCRM.', { exact: false })).toBeVisible();
  await expect(page.getByText('Демонстрационные сделки.', { exact: false })).toBeVisible();
  await expect(page.locator('.stat strong')).toHaveText(['6', '3', '2', '33,3%']);
  await expect(page.getByRole('link', { name: 'Все сделки: VPSville', exact: true })).toHaveText('6');
  await page.getByLabel('Период обзора канала').selectOption('custom');
  await page.getByLabel('Начало периода').fill('2026-09-01');
  await page.getByLabel('Конец периода').fill('2026-09-30');
  await page.getByRole('button', { name: 'Применить', exact: true }).click();
  await expect(page.locator('.stat strong')).toHaveText(['5', '2', '2', '40%']);
  await page.getByRole('link', { name: 'Успешные сделки: VPSville', exact: true }).click();
  await expect(page).toHaveURL(/dateFrom=2026-09-01.*dateTo=2026-09-30.*category=won/);
  await expect(page.getByText('2 записей', { exact: false })).toBeVisible();
  await page.getByRole('link', { name: 'Обзор канала', exact: true }).click();
  await expect(page.locator('.stat strong')).toHaveText(['6', '3', '2', '33,3%']);
  await page.getByLabel('Поиск партнёра', { exact: true }).fill('несуществующий');
  await expect(page.getByRole('heading', { name: 'Партнёры не найдены' })).toBeVisible();
  await page.getByRole('button', { name: 'Сбросить фильтры' }).click();
  await page.getByLabel('Фильтр партнёров').selectOption('empty');
  await expect(page.getByRole('heading', { name: 'Партнёры не найдены' })).toBeVisible();
  await page.getByLabel('Фильтр партнёров').selectOption('all');
  const download = page.waitForEvent('download');
  await page.getByRole('button', { name: 'Экспорт CSV' }).click();
  expect((await download).suggestedFilename()).toBe('partner-channel.csv');
  await page.screenshot({ path: '../.local/channel-dashboard.png', fullPage: true });
});

test('partial CRM data stays explicit and mobile overview fits the screen', async ({ page }) => {
  await page.route('**/api/admin/dashboard*', async route => {
    const response = await route.fetch(); const data = await response.json();
    data.totalPartners += 1;
    data.partners.push({ id: 9999, name: 'Недоступный партнёр', isActive: true, available: false,
      totalLeads: null, activeLeads: null, wonDeals: null, lostDeals: null, conversionRate: null, lastLeadUpdatedAt: null });
    await route.fulfill({ response, json: data });
  });
  await page.setViewportSize({ width: 390, height: 844 }); await login(page);
  await expect(page.getByRole('alert')).toContainText('Сводка неполная');
  await expect(page.getByText('Данные CRM недоступны', { exact: true })).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  const failedRow = page.getByRole('row', { name: /Недоступный партнёр/ });
  await expect(failedRow.getByRole('cell', { name: '—', exact: true })).toHaveCount(5);
  await page.screenshot({ path: '../.local/channel-mobile.png', fullPage: true });
});

test('partner cannot open channel-wide analytics', async ({ page }) => {
  await login(page, 'vpsville');
  await expect(page.getByRole('heading', { name: 'Здравствуйте, VPSville' })).toBeVisible();
  await page.goto('/admin/dashboard');
  await expect(page).toHaveURL(/\/dashboard$/);
  const response = await page.request.get('/api/admin/dashboard'); expect(response.status()).toBe(403);
});

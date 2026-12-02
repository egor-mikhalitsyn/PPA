import { test, expect, type Page } from '@playwright/test';

const password = process.env.PORTAL_E2E_PASSWORD;
test.beforeAll(() => { if (!password || !process.env.ConnectionStrings__DefaultConnection) throw new Error('Use scripts/test-frontend.ps1 with a disposable database.'); });
async function login(page: Page, login: string) {
  await page.goto('/login'); await page.getByLabel('Логин', { exact: true }).fill(login);
  await page.getByLabel('Пароль', { exact: true }).fill(password!); await page.getByRole('button', { name: 'Войти в кабинет' }).click();
  await expect(page).toHaveURL(login === 'admin' ? /\/admin\/dashboard$/ : /\/dashboard$/);
}

test('admin configures a non-agency program, catalog and reward rules for partners', async ({ page, browser }) => {
  await login(page, 'admin');
  await page.getByRole('link', { name: 'Конструктор программы', exact: true }).click();
  await page.getByLabel('Название программы', { exact: true }).fill('Логистика — партнёрам');
  await page.getByLabel('Название компании', { exact: true }).fill('Складской оператор');
  await page.getByLabel('Описание программы').fill('Рекомендуйте складские услуги и отслеживайте вознаграждение.');
  await page.getByLabel('Сайт компании', { exact: true }).fill('https://example.com');
  await page.getByLabel('Ссылка для связи', { exact: true }).fill('https://example.com/contact');
  await page.getByLabel('Основной цвет', { exact: true }).fill('#24533b');
  await page.getByRole('button', { name: 'Сохранить настройки', exact: true }).click();
  await expect(page.getByRole('status')).toHaveText('Настройки программы сохранены.');
  await expect(page.locator('.sidebar-brand .brand')).toContainText('Логистика — партнёрам');
  await expect(page).toHaveTitle('Логистика — партнёрам');

  await page.getByRole('button', { name: 'Предложения', exact: true }).click();
  await page.getByLabel('Название предложения', { exact: true }).fill('Аренда склада');
  await page.getByLabel('Значение в CRM и материалах', { exact: true }).fill('WAREHOUSE');
  await page.getByLabel('Описание предложения', { exact: true }).fill('Склад для хранения товаров и обработки заказов.');
  await page.getByLabel('Кому подходит', { exact: true }).fill('Магазины и производители');
  await page.getByLabel('Что уточнить у клиента', { exact: false }).fill('Какая нужна площадь?\nНа какой срок нужен склад?');
  await page.getByRole('button', { name: 'Сохранить предложение', exact: true }).click();
  await expect(page.getByRole('status').filter({ hasText: /^Предложение сохранено\.$/ })).toBeVisible();
  await page.getByRole('button', { name: 'Вознаграждения', exact: true }).click();
  const rule = page.locator('.reward-rule-form');
  await rule.getByLabel('Действуют с', { exact: true }).fill('2026-01-01');
  await rule.getByLabel('Процент вознаграждения', { exact: true }).fill('12.5');
  await rule.getByLabel('Описание условий', { exact: true }).fill('Общие условия программы');
  await rule.getByRole('button', { name: 'Сохранить правило', exact: true }).click();
  await expect(page.locator('.terms-version').first()).toContainText('12.5%');
  await rule.getByLabel('Действуют с', { exact: true }).fill('2026-01-01');
  await rule.getByLabel('Предложение', { exact: true }).selectOption('WAREHOUSE');
  await rule.getByLabel('Способ расчёта', { exact: true }).selectOption('Fixed');
  await rule.getByLabel('Сумма вознаграждения, ₽', { exact: true }).fill('5000');
  await rule.getByLabel('Периодичность', { exact: true }).selectOption('OneTime');
  await rule.getByLabel('Описание условий', { exact: true }).fill('Фиксированное вознаграждение за склад');
  await rule.getByRole('button', { name: 'Сохранить правило', exact: true }).click();
  await expect(page.locator('.terms-version')).toHaveCount(2);
  await page.evaluate(() => window.scrollTo(0, 0));
  await page.screenshot({ path: '../.local/program-builder.png', fullPage: true });

  const partnerContext = await browser.newContext({ baseURL: new URL(page.url()).origin });
  try {
    const partner = await partnerContext.newPage(); await login(partner, 'vpsville');
    await expect(partner.locator('.sidebar-brand .brand')).toContainText('Логистика — партнёрам');
    await partner.getByRole('link', { name: 'Каталог предложений', exact: true }).click();
    await expect(partner.getByRole('heading', { name: 'Аренда склада', exact: true })).toBeVisible();
    await partner.getByRole('button', { name: 'Подробнее о предложении', exact: true }).click();
    await expect(partner.getByText('Какая нужна площадь?', { exact: true })).toBeVisible();
    await partner.getByRole('link', { name: 'Условия вознаграждения', exact: true }).click();
    await expect(partner.locator('.terms-version')).toHaveCount(2);
    await expect(partner.getByText('Фиксированное вознаграждение за склад', { exact: true })).toBeVisible();
    await partner.goto('/admin/program'); await expect(partner).toHaveURL(/\/dashboard$/);
    await partner.setViewportSize({ width: 390, height: 844 }); await partner.goto('/advisor');
    await expect(partner.getByRole('heading', { name: 'Каталог предложений', exact: true })).toBeVisible();
    expect(await partner.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
    await partner.screenshot({ path: '../.local/program-catalog-mobile.png', fullPage: true });
  } finally { await partnerContext.close(); }
  await page.getByRole('button', { name: 'Предложения', exact: true }).click();
  await page.getByRole('button', { name: /Аренда склада.*Редактировать/ }).click();
  await expect(page.getByLabel('Значение в CRM и материалах')).toHaveAttribute('readonly', '');
  await page.getByLabel('Показывать партнёрам', { exact: true }).uncheck();
  await page.getByRole('button', { name: 'Сохранить предложение', exact: true }).click();
  await expect(page.getByRole('status').filter({ hasText: /^Предложение сохранено\.$/ })).toBeVisible();
  await page.setViewportSize({ width: 390, height: 844 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
});

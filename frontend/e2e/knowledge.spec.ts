import { test, expect, type Page } from '@playwright/test';
const password = process.env.PORTAL_E2E_PASSWORD;
test.beforeAll(() => { if (!password || !process.env.ConnectionStrings__DefaultConnection) throw new Error('Run scripts/test-frontend.ps1 with a disposable database.'); });
async function login(page: Page, login: string) { await page.goto('/login'); await page.getByLabel('Логин', { exact: true }).fill(login); await page.getByLabel('Пароль', { exact: true }).fill(password!); await page.getByRole('button', { name: 'Войти в кабинет' }).click(); await expect(page).toHaveURL(login === 'admin' ? /\/admin\/dashboard$/ : /\/dashboard$/); }

test('partner knowledge, favorites, script substitutions and clipboard', async ({ page, context }) => {
  await login(page, 'vpsville'); await expect(page.getByRole('heading', { name: 'Здравствуйте, VPSville' })).toBeVisible();
  await expect(page.locator('.aside-footer')).toHaveCount(0); await expect(page.getByRole('link', { name: 'Уведомления' })).toHaveCount(0);
  await page.getByRole('button', { name: 'Меню пользователя' }).click(); await expect(page.getByRole('button', { name: 'Выйти', exact: true })).toHaveCount(1);
  await expect(page.getByText('Сменить пароль')).toHaveCount(0); await page.keyboard.press('Escape'); await expect(page.getByRole('button', { name: 'Выйти', exact: true })).toHaveCount(0);
  await page.getByRole('button', { name: 'Свернуть навигацию' }).click(); await expect(page.locator('.shell')).toHaveClass(/sidebar-collapsed/); await page.getByRole('button', { name: 'Развернуть навигацию' }).click();
  await page.getByRole('navigation').getByRole('link', { name: 'База знаний', exact: true }).click(); await expect(page.getByRole('heading', { name: 'Начать здесь', exact: true })).toBeVisible();
  await expect(page.getByLabel('Услуга в базе знаний').getByRole('option', { name: 'SEO', exact: true })).toHaveCount(1);
  await expect(page.getByRole('alert')).toHaveCount(0);
  await page.getByLabel('Тип материала').selectOption('Script'); await page.getByRole('button', { name: 'Найти', exact: true }).click(); await expect(page.locator('.knowledge-card')).toHaveCount(12);
  await page.getByRole('link', { name: 'Клиент просит порекомендовать подрядчика', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Подготовьте сообщение' })).toBeVisible();
  await page.getByRole('button', { name: 'Развёрнутый', exact: true }).click();
  await page.getByLabel('Подстановка: Имя').fill('Алексей'); await page.getByLabel('Подстановка: Сайт').fill('https://example.ru'); await page.getByLabel('Подстановка: Задача').fill('больше заявок');
  await expect(page.getByLabel('Готовое сообщение')).toHaveValue(/Алексей.*больше заявок.*https:\/\/example.ru/);
  await context.grantPermissions(['clipboard-read', 'clipboard-write'], { origin: new URL(page.url()).origin });
  await page.getByRole('button', { name: 'Скопировать', exact: true }).click(); await expect(page.getByRole('status')).toContainText('Скопировано');
  const copied = await page.evaluate(() => navigator.clipboard.readText()); expect(copied).toContain('Алексей'); expect(copied).not.toContain('[Имя]'); expect(copied).toContain('https://example.ru');
  await page.getByRole('button', { name: 'В избранное', exact: true }).click(); await expect(page.getByRole('button', { name: 'В избранном', exact: true })).toBeVisible();
  await page.screenshot({ path: '../.local/knowledge-script.png', fullPage: true });
  await page.goto('/knowledge?favorites=true'); await expect(page.getByRole('link', { name: 'Клиент просит порекомендовать подрядчика', exact: true })).toBeVisible();
  await page.goto('/knowledge?service=SEO'); await page.screenshot({ path: '../.local/knowledge-library.png', fullPage: true });
  await page.goto('/dashboard'); await page.getByLabel('Период аналитики').selectOption('month'); await expect(page.locator('.stat strong')).toHaveText(['1', '1', '0', '0%']);
  await page.getByRole('link', { name: /В работе/ }).click(); await expect(page).toHaveURL(/category=active/); await page.getByRole('link', { name: 'Romashka LLC' }).click(); await page.getByRole('link', { name: 'К списку сделок' }).click(); await expect(page).toHaveURL(/category=active/);
});

test('admin publishes a draft, hides a category and preserves edits on import', async ({ page, browser }) => {
  await login(page, 'admin'); await page.getByRole('link', { name: 'База знаний', exact: true }).click(); await page.getByRole('link', { name: 'Создать материал' }).click();
  const title = 'Тестовый гайд ' + Date.now(); await page.getByLabel('Заголовок', { exact: true }).fill(title); await page.getByLabel('Краткое описание', { exact: true }).fill('Материал для проверки публикации'); await page.getByLabel('Содержание', { exact: true }).fill('## Пример\n\n<script>window.injected=true</script>');
  await page.getByRole('button', { name: 'Предварительный просмотр' }).click(); await expect(page.locator('.article-body')).toContainText('<script>'); expect(await page.evaluate(() => (window as unknown as { injected?: boolean }).injected)).toBeUndefined();
  await page.getByRole('button', { name: 'Сохранить материал' }).click(); await expect(page).toHaveURL(/\/admin\/knowledge\/\d+$/); await expect(page.getByRole('heading', { name: title, exact: true })).toBeVisible(); const id = new URL(page.url()).pathname.split('/').pop();
  const partnerContext = await browser.newContext({ baseURL: new URL(page.url()).origin }); const partner = await partnerContext.newPage(); await login(partner, 'vpsville'); await partner.goto('/knowledge/' + id); await expect(partner.getByRole('alert')).toContainText('Запись не найдена');
  await page.getByRole('link', { name: 'Редактировать', exact: true }).click(); await page.getByLabel('Опубликован', { exact: true }).check(); await page.getByRole('button', { name: 'Сохранить материал' }).click();
  await expect(page.getByRole('heading', { name: title, exact: true })).toBeVisible(); await partner.reload(); await expect(partner.getByRole('heading', { name: title, exact: true })).toBeVisible();
  await page.goto('/admin/knowledge/categories'); await page.getByRole('button', { name: 'Быстрый старт', exact: false }).click(); await page.getByLabel('Опубликована', { exact: true }).uncheck(); await page.getByRole('button', { name: 'Сохранить категорию' }).click();
  await expect(page.locator('.knowledge-category-list')).toContainText('Скрыта'); await partner.reload(); await expect(partner.getByRole('alert')).toContainText('Запись не найдена');
  await page.goto('/admin/knowledge'); await page.getByRole('button', { name: 'Импортировать пример: маркетинговое агентство' }).click(); await expect(page.getByRole('status')).toContainText('Добавлено материалов: 0');
  await partner.reload(); await expect(partner.getByRole('alert')).toContainText('Запись не найдена');
  await page.goto('/admin/knowledge/categories'); await page.getByRole('button', { name: 'Быстрый старт', exact: false }).click(); await page.getByLabel('Опубликована', { exact: true }).check(); await page.getByRole('button', { name: 'Сохранить категорию' }).click(); await expect(page.locator('.knowledge-category-list')).not.toContainText('Скрыта');
  await partnerContext.close();
});

test('admin configures a public status and sees its audit record', async ({ page }) => {
  await login(page, 'admin'); await page.getByRole('link', { name: 'Статусы', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Публичные статусы' })).toBeVisible();
  await page.getByLabel('Публичное название', { exact: true }).fill('Проверка статуса'); await page.getByLabel('ID воронки', { exact: true }).fill('999'); await page.getByLabel('ID этапа в amoCRM', { exact: true }).fill('10099');
  await page.getByLabel('Категория', { exact: true }).selectOption('Won'); await page.getByRole('button', { name: 'Сохранить статус', exact: true }).click();
  await expect(page.getByRole('status')).toContainText('Настройки сохранены'); await expect(page.getByRole('cell', { name: 'Проверка статуса', exact: true })).toBeVisible();
  await page.getByRole('link', { name: 'Журнал действий', exact: true }).click(); await expect(page.getByRole('cell', { name: 'Создание статуса', exact: true })).toBeVisible();
  await expect(page.getByRole('row').filter({ has: page.getByRole('cell', { name: 'Создание статуса', exact: true }) })).toContainText('admin');
});

test('knowledge and script composer fit mobile screens', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 }); await login(page, 'vpsville'); await page.goto('/knowledge?kind=Script');
  await expect(page.getByRole('heading', { name: 'База знаний', exact: true })).toBeVisible(); expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.getByRole('link', { name: 'Клиент просит порекомендовать подрядчика', exact: true }).click(); await expect(page.getByLabel('Готовое сообщение')).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true); await page.screenshot({ path: '../.local/knowledge-mobile.png', fullPage: true });
});

import { test, expect, type Page } from '@playwright/test';

const password = process.env.PORTAL_E2E_PASSWORD;
test.beforeAll(() => { if (!password || !process.env.ConnectionStrings__DefaultConnection) throw new Error('Use scripts/test-frontend.ps1 with a disposable database.'); });
async function register(page: Page, slug: string, name: string) {
  await page.goto('/register'); await page.getByLabel('Название компании', { exact: true }).fill(name);
  await page.getByLabel('Код компании', { exact: true }).fill(slug); await page.getByLabel('Логин владельца').fill('owner');
  await page.getByLabel('Пароль владельца').fill(password!); await page.getByRole('button', { name: 'Создать компанию', exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`/o/${slug}/login$`)); await login(page, slug, 'owner');
}
async function login(page: Page, slug: string, login: string) {
  await page.goto(`/o/${slug}/login`); await page.getByLabel('Логин', { exact: true }).fill(login);
  await page.getByLabel('Пароль', { exact: true }).fill(password!); await page.getByRole('button', { name: 'Войти в кабинет' }).click();
  await expect(page).toHaveURL(new RegExp(`/o/${slug}/admin/dashboard$`));
}
async function partner(page: Page, slug: string, name: string) {
  await page.goto(`/o/${slug}/admin/partners/new`); await page.getByLabel('Название', { exact: true }).fill(name);
  await page.getByLabel('Логин', { exact: true }).fill('partner'); await page.getByLabel('Partner ID в amoCRM').fill('17');
  await page.getByLabel('Пароль партнёра').fill(password!); await page.getByRole('button', { name: 'Создать партнёра', exact: true }).click();
  await expect(page.getByRole('heading', { name, exact: true })).toBeVisible();
  return new URL(page.url()).pathname;
}

test('two companies keep partners, shared materials and CRM configuration separate', async ({ page, browser }) => {
  const unique = Date.now().toString(); const a = 'warehouse-' + unique, b = 'retail-' + unique;
  await register(page, a, 'Складская компания'); const partnerPathA = await partner(page, a, 'Партнёр склада');
  const secondContext = await browser.newContext({ baseURL: new URL(page.url()).origin });
  const publicContext = await browser.newContext({ baseURL: new URL(page.url()).origin });
  try {
    const second = await secondContext.newPage(); await register(second, b, 'Магазин'); await partner(second, b, 'Партнёр магазина');
    await second.goto(`/o/${b}/admin/partners`); await expect(second.getByRole('link', { name: 'Партнёр магазина', exact: true })).toBeVisible();
    await expect(second.getByText('Партнёр склада', { exact: true })).toHaveCount(0);
    await page.goto(`/o/${a}/admin/partners`); await expect(page.getByRole('link', { name: 'Партнёр склада', exact: true })).toBeVisible();
    const foreignIdPath = partnerPathA.replace(`/o/${a}`, '');
    const denied = await second.request.get('/api' + foreignIdPath, { headers: { 'X-Organization-Slug': b } }); expect(denied.status()).toBe(404);
    const mismatchedCookie = await page.request.get('/api/admin/partners', { headers: { 'X-Organization-Slug': b } }); expect(mismatchedCookie.status()).toBe(401);
    expect((await page.request.get('/api/auth/me', { headers: { 'X-Organization-Slug': a } })).ok()).toBe(true);

    await page.goto(`/o/${a}/admin/resources`); await page.getByRole('button', { name: 'Создать материал для клиента' }).click();
    await page.getByLabel('Заголовок', { exact: true }).fill('Склад: предложение для заказчика');
    await page.getByLabel('Краткое описание', { exact: true }).fill('Условия складского обслуживания');
    await page.getByLabel('Текст материала', { exact: true }).fill('Содержимое складской компании');
    await page.getByLabel('Проверен и опубликован для внешней отправки').check();
    await page.getByRole('button', { name: 'Сохранить клиентский материал' }).click();
    const link = page.getByRole('link', { name: 'Открыть', exact: true }); await expect(link).toHaveAttribute('href', new RegExp(`^/o/${a}/materials/`));
    const href = (await link.getAttribute('href'))!; const publicPage = await publicContext.newPage();
    await publicPage.goto(href); await expect(publicPage.getByText('Содержимое складской компании', { exact: true })).toBeVisible();
    await publicPage.goto(href.replace(`/o/${a}`, `/o/${b}`)); await expect(publicPage.getByRole('alert')).toBeVisible();
    await expect(publicPage.getByText('Содержимое складской компании', { exact: true })).toHaveCount(0);

    await page.goto(`/o/${a}/admin/integration`); await page.getByText('Настройки подключения этой компании', { exact: true }).click();
    await page.getByLabel('Адрес аккаунта amoCRM').fill('https://company-a.amocrm.ru'); await page.getByLabel('Client ID', { exact: true }).fill('company-a');
    await page.getByLabel('Client Secret', { exact: true }).fill('test-secret-a'); await page.getByLabel('Redirect URI', { exact: true }).fill('https://example.com/callback');
    await page.getByRole('button', { name: 'Сохранить подключение', exact: true }).click();
    await expect(page.getByRole('status').filter({ hasText: /^Настройки подключения сохранены\.$/ })).toBeVisible();
    const bConfig = await second.request.get('/api/admin/integration/configuration', { headers: { 'X-Organization-Slug': b } });
    expect((await bConfig.json()).hasClientSecret).toBe(false);
    const aConfig = await page.request.get('/api/admin/integration/configuration', { headers: { 'X-Organization-Slug': a } });
    expect(await aConfig.text()).not.toContain('test-secret-a');
  } finally { await publicContext.close(); await secondContext.close(); }
});

test('partner contacts and manager history survive reloads', async ({ page }) => {
  const slug = 'contacts-' + Date.now();
  await register(page, slug, 'Программа контактов');
  await partner(page, slug, 'Партнёр с контактами');
  const contacts = page.getByRole('heading', { name: 'Контакты партнёра', exact: true }).locator('..');
  await contacts.getByRole('button', { name: 'Добавить контакт', exact: true }).click();
  await contacts.getByLabel('Имя контакта', { exact: true }).fill('Анна Тестовая');
  await contacts.getByLabel('Должность', { exact: true }).fill('Руководитель');
  await contacts.getByLabel('Телефон контакта', { exact: true }).fill('+7 900 000 00 01');
  await contacts.getByLabel('Почта контакта', { exact: true }).fill('anna@example.test');
  await contacts.getByRole('button', { name: 'Сохранить контакт', exact: true }).click();
  await expect(contacts.getByRole('status').filter({ hasText: 'Контакт сохранён.' })).toHaveText('Контакт сохранён.');
  await page.reload();
  await expect(contacts.getByRole('heading', { name: 'Анна Тестовая', exact: true })).toBeVisible();
  await expect(contacts).toContainText('anna@example.test');
  const members = page.getByRole('heading', { name: 'Представители партнёра' }).locator('..');
  await expect(members.getByText('partner', { exact: true })).toHaveCount(1);
  await expect(members.getByText('anna@example.test', { exact: true })).toHaveCount(0);
  await contacts.getByRole('button', { name: 'Изменить контакт Анна Тестовая', exact: true }).click();
  await contacts.getByLabel('В архиве', { exact: true }).check();
  await contacts.getByRole('button', { name: 'Сохранить контакт', exact: true }).click();
  await expect(contacts.getByRole('status').filter({ hasText: 'Контакт сохранён.' })).toHaveText('Контакт сохранён.');
  await expect(contacts).toContainText('В архиве');
  const assignment = page.getByRole('heading', { name: 'Ответственный сотрудник', exact: true }).locator('..');
  await assignment.getByLabel('Ответственный менеджер').selectOption({ label: 'owner' });
  await assignment.getByRole('button', { name: 'Назначить ответственного', exact: true }).click();
  await expect(assignment.getByRole('listitem')).toContainText('Не назначен → owner');
  await page.reload();
  await expect(assignment.getByLabel('Ответственный менеджер')).not.toHaveValue('');
  await assignment.getByLabel('Ответственный менеджер').selectOption('');
  await assignment.getByRole('button', { name: 'Назначить ответственного', exact: true }).click();
  await expect(assignment.getByRole('listitem')).toHaveCount(2);
  await expect(assignment.getByRole('listitem').first()).toContainText('owner → Не назначен');
  await page.reload();
  await expect(contacts).toContainText('В архиве');
  await expect(assignment.getByRole('listitem')).toHaveCount(2);
  await page.setViewportSize({ width: 390, height: 844 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  await page.screenshot({ path: '../.local/partner-relationships-mobile.png', fullPage: true });
});

test('partner representatives receive scoped access and can be revoked', async ({ page, browser }) => {
  const slug = 'representatives-' + Date.now();
  await register(page, slug, 'Программа представителей');
  await partner(page, slug, 'Компания партнёра');
  const section = page.getByRole('heading', { name: 'Представители партнёра' }).locator('..');
  await section.getByRole('button', { name: 'Пригласить представителя' }).click();
  const invitation = section.getByLabel('Ссылка приглашения');
  await expect(invitation).toHaveValue(/#invite=/);
  const context = await browser.newContext({ baseURL: new URL(page.url()).origin });
  try {
    const member = await context.newPage();
    await member.goto(await invitation.inputValue());
    await member.getByLabel('Ваш логин').fill('representative');
    await member.getByLabel('Ваш пароль').fill(password!);
    await member.getByRole('button', { name: 'Принять приглашение', exact: true }).click();
    await expect(member.getByRole('heading', { name: 'Доступ создан' })).toBeVisible();
    await member.getByRole('link', { name: 'Войти в кабинет' }).click();
    await member.getByLabel('Логин', { exact: true }).fill('representative');
    await member.getByLabel('Пароль', { exact: true }).fill(password!);
    await member.getByRole('button', { name: 'Войти в кабинет' }).click();
    await expect(member).toHaveURL(new RegExp(`/o/${slug}/dashboard$`));
    const denied = await member.request.get('/api/admin/partners', { headers: { 'X-Organization-Slug': slug } });
    expect(denied.status()).toBe(403);
    await page.reload();
    const row = section.getByText('representative', { exact: true }).locator('..');
    await row.getByRole('button', { name: 'Отозвать доступ' }).click();
    await expect(row).toContainText('Доступ отозван');
    await member.reload();
    await expect(member).toHaveURL(new RegExp(`/o/${slug}/login$`));
  } finally { await context.close(); }
});

test('owner invites a colleague and revokes their existing session', async ({ page, browser }) => {
  const slug = 'team-' + Date.now(); await register(page, slug, 'Компания с командой');
  await page.getByRole('link', { name: 'Компания и сотрудники', exact: true }).click();
  await page.getByRole('button', { name: 'Создать приглашение сотрудника' }).click();
  const invitation = page.getByLabel('Ссылка приглашения', { exact: true }); await expect(invitation).toHaveValue(/#invite=/);
  const url = await invitation.inputValue(); const colleagueContext = await browser.newContext({ baseURL: new URL(page.url()).origin });
  try {
    const colleague = await colleagueContext.newPage(); await colleague.goto(url);
    await colleague.getByLabel('Ваш логин').fill('colleague'); await colleague.getByLabel('Ваш пароль').fill(password!);
    await colleague.getByRole('button', { name: 'Принять приглашение', exact: true }).click();
    await expect(colleague.getByRole('heading', { name: 'Доступ создан' })).toBeVisible(); await login(colleague, slug, 'colleague');
    await colleague.getByRole('link', { name: 'Компания и сотрудники', exact: true }).click();
    await expect(colleague.getByRole('button', { name: 'Создать приглашение сотрудника' })).toHaveCount(0);
    await page.reload(); await expect(page.getByText('colleague', { exact: true })).toBeVisible();
    await page.getByRole('button', { name: 'Отключить сотрудника', exact: true }).click();
    await expect(page.getByText('Администратор · Отключён', { exact: true })).toBeVisible();
    await colleague.goto(`/o/${slug}/admin/dashboard`); await expect(colleague).toHaveURL(new RegExp(`/o/${slug}/login$`));
    await page.evaluate(() => window.scrollTo(0, 0)); await page.screenshot({ path: '../.local/organization-team.png', fullPage: true });
    await page.setViewportSize({ width: 390, height: 844 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
    await page.screenshot({ path: '../.local/organization-team-mobile.png', fullPage: true });
  } finally { await colleagueContext.close(); }
});

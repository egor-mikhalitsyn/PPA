import { defineConfig, devices } from '@playwright/test';
const apiUrl = process.env.PORTAL_API_URL ?? 'http://localhost:5080';
const frontendUrl = `http://localhost:${process.env.PORTAL_FRONTEND_PORT ?? 5173}`;
const apiAssembly = process.env.PORTAL_E2E_API_ASSEMBLY ?? 'bin/Debug/net8.0/PartnerPortal.Api.dll';
export default defineConfig({
  testDir: process.env.PORTAL_E2E_TEST_DIR ?? './e2e', workers: 1, timeout: 180000, retries: 0,
  reporter: 'list', outputDir: '../.local/playwright-results',
  use: { ...devices['Desktop Chrome'], channel: 'msedge', baseURL: frontendUrl, actionTimeout: 15000, navigationTimeout: 30000, screenshot: 'only-on-failure', trace: 'retain-on-failure' },
  webServer: [
    { command: `dotnet "${apiAssembly}"`, cwd: '../src/PartnerPortal.Api', url: apiUrl + '/health', timeout: 120000, reuseExistingServer: false,
      env: { ASPNETCORE_ENVIRONMENT: 'Development', ASPNETCORE_URLS: apiUrl, 'Portal__AllowedOrigins__0': frontendUrl, 'Portal__ApplyMigrationsOnStartup': 'true', 'DevelopmentSeed__Enabled': 'true' } },
    { command: 'npm run preview', url: frontendUrl, timeout: 60000, reuseExistingServer: false }
  ],
});

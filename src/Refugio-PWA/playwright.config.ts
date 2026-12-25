import { defineConfig, devices } from '@playwright/test';
import { mkdirSync, rmSync } from 'node:fs';
import path from 'node:path';

// The PWA as production serves it: exported into e2e/.server/wwwroot/m (npm run e2e:stage) and
// served by the built .NET app. Staging gives the production CSP with the demo seed account.
// The server runs in e2e/.server with that folder's wwwroot as web root, so its shelter.db and the
// photos the tests upload are throwaway, never the dev ones.
const port = 5111;
const serverDir = path.join(__dirname, 'e2e', '.server');
mkdirSync(serverDir, { recursive: true });
// A fresh seed every run: rows the tests add would otherwise pile up and push later runs' rows out of view.
// Only in the main process: workers load this file again while the server holds the database open.
if (!process.env.TEST_WORKER_INDEX) {
  for (const file of ['shelter.db', 'shelter.db-shm', 'shelter.db-wal']) rmSync(path.join(serverDir, file), { force: true });
}

export default defineConfig({
  testDir: './e2e',
  testMatch: '*.e2e.ts',
  fullyParallel: false,
  workers: 1,
  use: { baseURL: `http://localhost:${port}` },
  projects: [
    { name: 'iphone', use: { ...devices['iPhone 15'] } },
    { name: 'pixel', use: { ...devices['Pixel 7'] } },
  ],
  webServer: {
    command: `dotnet "${path.resolve(__dirname, '../Refugio.Web/bin/Debug/net10.0/Refugio.Web.dll')}"`,
    cwd: serverDir,
    url: `http://localhost:${port}/api/antiforgery/token`,
    reuseExistingServer: false,
    env: {
      ASPNETCORE_ENVIRONMENT: 'Staging',
      ASPNETCORE_URLS: `http://localhost:${port}`,
      ASPNETCORE_CONTENTROOT: path.resolve(__dirname, '../Refugio.Web'),
      ASPNETCORE_WEBROOT: path.join(serverDir, 'wwwroot'),
      // Every test logs in; the default 5 logins a minute would answer 429. Same as ShelterWebFactory.
      Auth__RateLimitPermitLimit: '1000',
    },
  },
});

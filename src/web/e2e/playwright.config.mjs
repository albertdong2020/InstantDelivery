import { resolve } from 'node:path';
import { defineConfig } from '@playwright/test';

const out = process.env.E2E_OUT ?? resolve(import.meta.dirname, '../test-results');

export default defineConfig({
  testDir: import.meta.dirname,
  outputDir: resolve(out, 'failures'),
  forbidOnly: true,
  retries: 0,                 // 重跑才过的，不算过
  workers: 1,                 // 共用一个数据库，一个一个来
  timeout: 30_000,
  expect: { timeout: 7_000 },
  reporter: [['line'], ['json', { outputFile: resolve(out, 'report.json') }]],
  use: {
    baseURL: process.env.WEB_URL ?? 'http://localhost:4173',
    testIdAttribute: 'data-testid',
    viewport: { width: 1400, height: 900 },
    locale: 'pl-PL',
    timezoneId: 'America/Toronto',   // 在 UTC 以西：日期被当成时间换算时，会早一天，测试就能发现
    screenshot: 'only-on-failure',
    launchOptions: { executablePath: process.env.CHROMIUM_PATH || undefined },
  },
});

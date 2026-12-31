// migrator.py selftest 用：在验收的 container 里，浏览器能不能打开打包好的网页。不调用 API，不花钱。
import { chromium } from '@playwright/test';

const browser = await chromium.launch({ executablePath: process.env.CHROMIUM_PATH || undefined });
const page = await browser.newPage();
await page.goto('http://localhost:4173/portal/any/deep/link');
await page.waitForFunction(() => document.getElementById('root')?.childElementCount > 0, null, { timeout: 10_000 });
console.log(`前端工具：通过（Chromium ${browser.version()}）`);
await browser.close();

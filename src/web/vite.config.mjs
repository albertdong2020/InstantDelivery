// 人写的，Agent 不能改：打包时会执行这个文件。
import { existsSync } from 'node:fs';
import { resolve } from 'node:path';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

const here = import.meta.dirname;
const staff = existsSync(resolve(here, 'app/staff/main.tsx'));      // 批 11 才有员工门户

// 两个 SPA 共用一个来源：/staff 开头的页面给员工门户，其余给客户网站
const twoApps = {
  name: 'two-apps',
  configureServer: (server) => { server.middlewares.use(route); },
  configurePreviewServer: (server) => { server.middlewares.use(route); },
};
function route(req, _res, next) {
  const path = (req.url ?? '/').split('?')[0];
  if (/^\/staff(\/|$)/.test(path) && !/\.\w+$/.test(path)) req.url = '/staff/index.html';
  next();
}

// 浏览器只看到一个来源，Cookie 才能是 SameSite=Strict；/api 去掉前缀转给 ASP.NET Core
const proxy = {
  '/api': {
    target: process.env.API_URL ?? 'http://127.0.0.1:5080',
    rewrite: (path) => path.replace(/^\/api/, ''),
  },
};

export default defineConfig({
  root: here,
  cacheDir: process.env.VITE_CACHE ?? resolve(here, 'node_modules/.vite'),
  plugins: [react(), twoApps],
  server: { port: 5173, strictPort: true, proxy },
  preview: { port: 4173, strictPort: true, proxy },
  build: {
    rolldownOptions: {
      input: { site: resolve(here, 'index.html'), ...(staff && { staff: resolve(here, 'staff/index.html') }) },
    },
  },
});

// 浏览器测试共用的工具。只靠 data-testid 找元素，见 docs/前端约定.md。
import { mkdirSync, readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { test as base, expect } from '@playwright/test';

export { expect };

// ---- mutant：不改代码，改 API 和页面之间的来往，看测试抓不抓得到（migrator.py mutate 会改 fault.txt）
const fault = readFileSync(resolve(import.meta.dirname, 'fault.txt'), 'utf8').trim();
const write = (r) => r.method() !== 'GET' && !/\/Account\/Log(in|out)$/.test(new URL(r.url()).pathname);
const drop = (r, ...names) => {
  const url = new URL(r.url());
  for (const key of [...url.searchParams.keys()]) if (names.includes(key.toLowerCase())) url.searchParams.delete(key);
  return url.href;
};
const FAULTS = {
  none: null,
  // 页面说成功，其实什么都没存
  'lost-writes': (route, r) => (write(r) ? route.fulfill({ status: 200, contentType: 'application/json', body: '1' }) : route.fallback()),
  // 运费永远是 1
  'cost-one': (route, r) => (/Packages\/Cost/i.test(r.url()) ? route.fulfill({ json: 1 }) : route.fallback()),
  // 历史的顺序倒过来
  'history-reversed': async (route, r) => {
    if (!/\/History$/i.test(r.url())) return route.fallback();
    const answer = await route.fetch();
    return answer.ok() ? route.fulfill({ response: answer, json: (await answer.json()).reverse() }) : route.fulfill({ response: answer });
  },
  // 筛选不起作用
  'no-filters': (route, r) => route.fallback({ url: drop(r, 'firstname', 'lastname', 'email', 'registrationnumber', 'brand', 'model', 'id', 'status') }),
  // 排序不起作用
  'no-sort': (route, r) => route.fallback({ url: drop(r, 'sortproperty', 'sortdirection') }),
  // 永远是第一页
  'first-page': (route, r) => {
    const url = new URL(r.url());
    for (const key of [...url.searchParams.keys()]) if (key.toLowerCase() === 'pageindex') url.searchParams.set(key, '1');
    return route.fallback({ url: url.href });
  },
  // 不管谁登录，都说是行政员工
  'one-role': (route, r) => (/Account\/Roles$/.test(r.url()) && r.method() === 'GET'
    ? route.fetch().then((a) => (a.ok() ? route.fulfill({ json: [2] }) : route.fulfill({ response: a }))) : route.fallback()),
  // 保存时工资变成 0
  'salary-zero': (route, r) => (write(r) && /\/Employees$/.test(new URL(r.url()).pathname)
    ? route.fallback({ postData: JSON.stringify({ ...r.postDataJSON(), salary: 0 }) }) : route.fallback()),
  // 寄件时体积的长、宽写反
  'swap-sides': (route, r) => {
    if (!write(r) || !/\/(SendPackage|Register)$/.test(new URL(r.url()).pathname) || !r.postDataJSON()?.shippingAddress) return route.fallback();
    const p = r.postDataJSON();
    return route.fallback({ postData: JSON.stringify({ ...p, length: p.width, width: p.length }) });
  },
  // API 说信没发出去，页面收到的却是发了
  'mail-lies': async (route, r) => {
    if (!write(r)) return route.fallback();
    const answer = await route.fetch();
    return route.fulfill({ response: answer, body: (await answer.text()).replace(/"emailSent":\s*false/, '"emailSent":true') });
  },
  // 统计里的数字都少 1
  'stats-off': async (route, r) => {
    if (!/Statistics/.test(r.url())) return route.fallback();
    const answer = await route.fetch();
    const less = (x) => (typeof x === 'number' ? x - 1 : Array.isArray(x) ? x.map((i) => ({ ...i, count: i.count - 1 }))
      : Object.fromEntries(Object.entries(x).map(([k, v]) => [k, less(v)])));
    return route.fulfill({ response: answer, json: less(await answer.json()) });
  },
};
if (!(fault in FAULTS)) throw new Error(`fault.txt：没有 ${fault}`);

export const test = base.extend({
  // 每个用例都顺带查：页面没有抛异常，也没有向外面发请求
  page: async ({ page, baseURL }, use) => {
    const wrong = [];
    page.on('pageerror', (e) => wrong.push(`页面抛出异常：${e.message}`));
    page.on('request', (r) => {
      if (/^https?:/.test(r.url()) && new URL(r.url()).origin !== new URL(baseURL).origin) wrong.push(`向外面发了请求：${r.url()}`);
    });
    if (FAULTS[fault]) await page.route('**/api/**', FAULTS[fault]);
    await use(page);
    expect(wrong, wrong.join('\n')).toEqual([]);
  },
  // 不经过界面直接问 API：准备数据，核对界面真的存进去了。它有自己的 Cookie，不影响页面的登录
  api: async ({ playwright, baseURL }, use) => {
    const open = [];
    await use(async (user) => {
      const context = await playwright.request.newContext({ baseURL });
      open.push(context);
      if (user) await signInApi(context, user);
      return new Client(context);
    });
    for (const context of open) await context.dispose();
  },
});

const PASSWORDS = { admin: 'admin123', employee: 'employee123', courier: 'courier123', customer: 'customer123' };
const passwordOf = (user) => PASSWORDS[user] ?? 'secret123';       // 测试自己注册的账号都用 secret123

async function signInApi(context, user) {
  const answer = await context.post('/api/Account/Login', { form: { username: user, password: passwordOf(user) } });
  expect(answer.status(), `用 API 登录 ${user}`).toBe(200);
}

class Client {
  constructor(context) { this.context = context; }
  async get(path) {
    const answer = await this.context.get('/api/' + path);
    expect(answer.ok(), `GET ${path} → ${answer.status()}`).toBe(true);
    return answer.json();
  }
  async send(method, path, data) {
    const answer = await this.context.fetch('/api/' + path, {
      method, ...(data !== undefined && { data: JSON.stringify(data), headers: { 'Content-Type': 'application/json' } }),
    });
    expect(answer.ok(), `${method} ${path} → ${answer.status()}`).toBe(true);
    return answer;
  }
  async status(path) { return (await this.context.get('/api/' + path)).status(); }
  /** 一页里的全部行，默认一次取 1000 条 */
  async rows(path, query = '') { return (await this.get(`${path}?PageSize=1000&PageIndex=1${query && '&' + query}`)).pageCollection; }
}

/** 直接带着 Cookie 打开页面，不走登录界面；登录界面自己有测试 */
export async function signIn(page, user) { await signInApi(page.request, user); }

export const t = (scope, id) => scope.getByTestId(id);
export const row = (page, id) => page.locator(`[data-testid="row"][data-id="${id}"]`);
export async function fill(scope, values) {
  for (const [field, value] of Object.entries(values)) await t(scope, `field-${field}`).fill(String(value));
}
export async function errors(scope, ...fields) {
  for (const field of fields) await expect(t(scope, `error-${field}`), `error-${field}`).toBeVisible();
}

let n = 0;
/** 每次都不同，所以重复运行也不会撞名。letters 只有小写字母：员工的名字不许有数字 */
export const unique = () => `t${Date.now().toString(36)}${n++}`;
export const letters = () => [...`${Date.now()}${n++}`].map((d) => 'abcdefghij'[+d]).join('');

export const ADDRESS = { street: 'Piotrkowska', number: '12', postalCode: '90-001', city: 'Radom', state: 'mazowieckie', country: 'Polska' };
export async function newCustomer(api) {
  const userName = unique();
  await (await api()).send('POST', 'Customers/Register', {
    userName, email: 'a@b.pl', password: 'secret123', confirmPassword: 'secret123', firstName: 'Zofia', lastName: 'Testowa',
    gender: 'Female', dateOfBirth: null, phoneNumber: '600700800', address: ADDRESS,
  });
  return userName;
}
export const parcel = (over = {}) => ({
  weight: 5, length: 40, width: 30, height: 20, sender: 'Zofia Testowa', recipient: 'Odbiorca Testowy', shippingAddress: ADDRESS, ...over,
});

/** 给人看的截图，和 docs/screens 里的老界面对照。不参与通过与否 */
export async function shot(page, name) {
  if (!process.env.E2E_SHOTS) return;
  mkdirSync(process.env.E2E_SHOTS, { recursive: true });
  await page.screenshot({ path: resolve(process.env.E2E_SHOTS, `${name}.png`), fullPage: true });
}

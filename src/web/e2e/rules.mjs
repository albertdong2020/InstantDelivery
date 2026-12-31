// docs/前端约定.md 第 2 节。类型检查看不出来的规矩，用文本查。
import { readdirSync, readFileSync } from 'node:fs';
import { dirname, join, relative, resolve, sep } from 'node:path';

const root = resolve(import.meta.dirname, '../app');
// 引用白名单：app/ 里的代码只能引用这几个包，和 app/ 自己的文件。没有 Bootstrap 的 JavaScript。
const packages = new Set(['react', 'react-dom/client', 'react-router', 'recharts', 'bootstrap/dist/css/bootstrap.min.css']);
// 禁用写法：逐行匹配，命中一条就算一处不合格。每项是 [正则, 报错时显示的原因]。
const banned = [
  // 浏览器存储：不许读写 localStorage、sessionStorage、document.cookie。登录靠浏览器自己带的 Cookie，脚本不用管。
  [/\b(localStorage|sessionStorage)\b|document\.cookie/, '浏览器存储'],
  // 把字符串当 HTML 或代码执行：innerHTML、dangerouslySetInnerHTML、eval()、new Function()。防脚本注入（XSS）。
  [/dangerouslySetInnerHTML|innerHTML|\beval\s*\(|new Function\s*\(/, '把字符串当代码或 HTML'],
  // 绕过打包范围：import.meta.glob 能不写 import 就批量引入文件，躲过下面的引用检查。
  [/import\.meta\.glob/, '绕过打包范围'],
  // any 类型：查 `: any`、`<any>`、`, any`、`(any`、`as any`。用了 any，TypeScript 就不再检查那个值。
  [/[:<,(]\s*any\b|\bas any\b/, 'any 类型'],
  // 外部地址：不许出现 http://、https://。页面只和自己的来源说话，API 一律走 /api/。
  [/https?:\/\//, '外部地址'],
];
// 关掉类型检查：@ts-ignore、@ts-expect-error、@ts-nocheck 本来就写在注释里，所以单独查没去掉注释的原文。
const tsOff = /@ts-(ignore|expect-error|nocheck)/;
// 波兰字母：界面文字只能写在 app/text/ 里，在别处出现就不合格。没有波兰字母的界面文字查不出来，要靠人看。
const polish = /[ąćęłńóśźżĄĆĘŁŃÓŚŹŻ]/;
const problems = [];

for (const entry of readdirSync(root, { recursive: true, withFileTypes: true })) {
  if (!entry.isFile()) continue;
  const file = join(entry.parentPath, entry.name);
  const name = relative(root, file).split(sep).join('/');
  const text = readFileSync(file, 'utf8');
  // 文件类型：app/ 里只许有 .ts、.tsx、.css。
  if (!/\.(tsx?|css)$/.test(name)) { problems.push(`${name}：只许有 .ts、.tsx、.css`); continue; }
  text.split('\n').forEach((line, i) => {
    if (tsOff.test(line)) problems.push(`${name}:${i + 1} 关掉类型检查：${line.trim().slice(0, 100)}`);
  });
  // 注释不算：块注释换成同样多的空行，行注释去掉（:// 前面有冒号的是网址，不是注释）
  const code = text.replace(/\/\*[\s\S]*?\*\//g, (c) => c.replace(/[^\n]/g, '')).replace(/(^|[^:'"`])\/\/.*$/gm, '$1');
  code.split('\n').forEach((line, i) => {
    // 上面 banned 里的每一条
    for (const [pattern, why] of banned) if (pattern.test(line)) problems.push(`${name}:${i + 1} ${why}：${line.trim().slice(0, 100)}`);
    // 波兰字母，app/text/ 除外
    if (!name.startsWith('text/') && polish.test(line)) problems.push(`${name}:${i + 1} 界面文字要放进 app/text/：${line.trim().slice(0, 100)}`);
  });
  // 引用：相对路径不许跑出 app/，其他的必须在 packages 白名单里。静态 import、export … from、import('…') 都查。
  for (const [, from] of text.matchAll(/(?:\bfrom|\bimport)\s*\(?\s*['"]([^'"]+)['"]/g)) {
    const inside = from.startsWith('.') && resolve(dirname(file), from).startsWith(root + sep);
    if (!inside && !packages.has(from)) problems.push(`${name}：不许引用 ${from}`);
  }
}
if (problems.length) {
  console.log(problems.slice(0, 40).join('\n'));
  console.log(`规矩：${problems.length} 处不合格，见 docs/前端约定.md 第 2 节`);
  process.exit(1);
}
console.log('规矩：通过');

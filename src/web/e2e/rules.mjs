// docs/前端约定.md 第 2 节。类型检查看不出来的规矩，用文本查。
import { readdirSync, readFileSync } from 'node:fs';
import { dirname, join, relative, resolve, sep } from 'node:path';

const root = resolve(import.meta.dirname, '../app');
const packages = new Set(['react', 'react-dom/client', 'react-router', 'recharts', 'bootstrap/dist/css/bootstrap.min.css']);
const banned = [
  [/\b(localStorage|sessionStorage)\b|document\.cookie/, '浏览器存储'],
  [/dangerouslySetInnerHTML|innerHTML|\beval\s*\(|new Function\s*\(/, '把字符串当代码或 HTML'],
  [/import\.meta\.glob|@ts-(ignore|expect-error|nocheck)/, '绕过打包范围或类型检查'],
  [/[:<,(]\s*any\b|\bas any\b/, 'any 类型'],
  [/https?:\/\//, '外部地址'],
];
const polish = /[ąćęłńóśźżĄĆĘŁŃÓŚŹŻ]/;
const problems = [];

for (const entry of readdirSync(root, { recursive: true, withFileTypes: true })) {
  if (!entry.isFile()) continue;
  const file = join(entry.parentPath, entry.name);
  const name = relative(root, file).split(sep).join('/');
  const text = readFileSync(file, 'utf8');
  if (!/\.(tsx?|css)$/.test(name)) { problems.push(`${name}：只许有 .ts、.tsx、.css`); continue; }
  // 注释不算：块注释换成同样多的空行，行注释去掉（:// 前面有冒号的是网址，不是注释）
  const code = text.replace(/\/\*[\s\S]*?\*\//g, (c) => c.replace(/[^\n]/g, '')).replace(/(^|[^:'"`])\/\/.*$/gm, '$1');
  code.split('\n').forEach((line, i) => {
    for (const [pattern, why] of banned) if (pattern.test(line)) problems.push(`${name}:${i + 1} ${why}：${line.trim().slice(0, 100)}`);
    if (!name.startsWith('text/') && polish.test(line)) problems.push(`${name}:${i + 1} 界面文字要放进 app/text/：${line.trim().slice(0, 100)}`);
  });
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


## 这一批还改前端

1. 先读 `docs/前端约定.md` 的第 2 节（规矩）。界面文字放在 `app/text/pl.ts`，已经有的直接用。
2. 只改“要求”里点名的界面，别的界面不动。
3. 除了 `--api`，还要跑这两个：

```bash
export PATH=/node_modules/.bin:$PATH
node src/web/e2e/rules.mjs && (cd src/web && tsc --noEmit)
bash migrator/verify.sh --web > /tmp/w.log 2>&1; tail -100 /tmp/w.log
```

第二个约需几分钟，最后一行要有“前端通过”。`--api` 和 `--web` 用同一个端口，一个跑完再跑另一个。不要自己跑 `vite`、`playwright`，也不要在后台留着程序。

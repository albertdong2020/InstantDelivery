#!/usr/bin/env bash
# 机器验收。本机的 container 和 CI 跑的是同一份，每过一批往后加。退出码 0 = 通过。
# Agent 改不了这个文件：外层程序只收 src/ 下的改动，验收 container 里 baseline/ 和 migrator/ 是只读的。
#
# 做到第几批：VERIFY_BATCH（migrator.py 传进来），没有就看 src/level.txt（CI），再没有就是批 1。
# 批 9 起是前端：后端的检查照跑，再打包前端，用真的浏览器走一遍（批次编号 10a、12b 这样的，数字部分用来比大小）。
# 批 16 起修 bug（16a 这样的）：录下那些 bug 的基线用例不再跑（BASELINE_FIXED），换成查正确行为的测试。
# --web：只做前端那几步；--api：不做前端那几步。都是给 Agent 反复跑用的，最后的验收和 CI 跑全部。
#
# 批 2 起要有 SQL Server：BASELINE_SQL 是连接串，BASELINE_BAK 是 .bak 在 SQL Server 那边的路径。
#
# 它防的是“做错了”，不是“蓄意骗过验收”：最后要靠人看 diff。
set -euo pipefail
cd "$(dirname "$0")/.."

tool=$(mktemp -d "$HOME/verify.XXXXXX")      # 尺子放在仓库外面
api=""; web=""
trap 'kill $api $web 2>/dev/null || true; rm -rf "$tool"' EXIT

# 基线测试复制出去再编译：原目录是只读的，而且没通过时它要写 .actual.json
build_baseline() {
  echo "== 编译基线测试"
  cp -r baseline "$tool/baseline"
  dotnet build "$tool/baseline/Baseline.Tests" -c Release --nologo -v quiet
  tests="$tool/baseline/Baseline.Tests/bin/Release/net11.0/Baseline.Tests.dll"
}

# 端口上还有以前留下的程序时，测到的会是旧的结果
port_free() {
  if (exec 3<>"/dev/tcp/127.0.0.1/$1") 2>/dev/null || (exec 3<>"/dev/tcp/::1/$1") 2>/dev/null; then
    echo "端口 $1 已经有程序在用，先把它关掉（自己在后台起的 API 或 vite？）"; exit 1
  fi
}

# start_api mail：再配上邮件服务器。那是测试自己起的假服务器，只在本机；没有测试在跑时，就是连不上
start_api() {
  echo "== 起新 API${1:+，配上假的邮件服务器}"
  port_free 5080
  (
    if [ "${1:-}" = mail ]; then
      export Email__Host=127.0.0.1 Email__Port=2525 Email__EnableSsl=false Email__From=noreply@example.com
    fi
    cd "src/InstantDelivery.Api/bin/Release/net11.0"
    ASPNETCORE_URLS=http://127.0.0.1:5080 ASPNETCORE_ENVIRONMENT=Production Logging__LogLevel__Default=Warning \
    ConnectionStrings__DbConnection="$BASELINE_SQL;Database=InstantDeliveryDb;MultipleActiveResultSets=true;Pooling=false" \
    exec dotnet InstantDelivery.Api.dll
  ) >"$tool/api.log" 2>&1 &
  api=$!
  wait_for http://127.0.0.1:5080/ "$api" "$tool/api.log"
}

stop_api() { kill "$api" 2>/dev/null || true; wait "$api" 2>/dev/null || true; api=""; }

# 任何回答都算起来了
wait_for() {
  for i in $(seq 60); do
    curl -s -o /dev/null --noproxy '*' "$1" && return
    if [ "$i" = 60 ] || ! kill -0 "$2" 2>/dev/null; then echo "$1 没起来："; tail -40 "$3"; exit 1; fi
    sleep 1
  done
}

# 前端。node_modules 在镜像里装在 /node_modules，Node 会一层层往上找；CI 里在 src/web 下
web_checks() {
  web_tools
  export E2E_OUT="$PWD/e2e-out" E2E_SHOTS="$PWD/e2e-out/shots"
  local files=() f
  if [ -n "${WEB_SPEC:-}" ]; then files=("e2e/$WEB_SPEC-")                 # mutate 用：只跑本批的
  else
    for f in src/web/e2e/*.spec.mjs; do                                # 文件名开头就是批次，做到哪批跑到哪批
      f=$(basename "$f"); f=${f%%-*}
      if [[ ! "$f" > "$pad" ]]; then files+=("e2e/$f-"); fi
    done
  fi
  echo "== 前端：规矩、类型、打包"
  node src/web/e2e/rules.mjs
  (cd src/web && tsc --noEmit && vite build --configLoader native --outDir "$tool/dist" --emptyOutDir) >"$tool/web.log" 2>&1 \
    || { tail -60 "$tool/web.log"; exit 1; }
  echo "== 前端：恢复数据库，起网页"
  dotnet "$tests" -noColor -explicit only -class Baseline.Tests.Tests.HarnessTests >"$tool/restore.log" 2>&1 || { tail -30 "$tool/restore.log"; exit 1; }
  port_free 4173
  (cd src/web && exec vite preview --configLoader native --outDir "$tool/dist") >"$tool/preview.log" 2>&1 &
  web=$!
  wait_for http://localhost:4173/ "$web" "$tool/preview.log"
  echo "== 前端：浏览器测试 ${files[*]}"
  (cd src/web && playwright test --config e2e/playwright.config.mjs "${files[@]}") >"$tool/e2e.log" 2>&1 || { tail -150 "$tool/e2e.log"; tail -20 "$tool/api.log"; exit 1; }
  # 跳过的、没找到的，都不能看起来像通过
  node -e '
    const s = JSON.parse(require("fs").readFileSync(process.argv[1], "utf8")).stats;
    console.log(`浏览器测试：通过 ${s.expected}，失败 ${s.unexpected}，跳过 ${s.skipped}`);
    process.exit(s.expected > 0 && !s.unexpected && !s.skipped && !s.flaky ? 0 : 1)' "$E2E_OUT/report.json"
}

web_tools() { export PATH="$PWD/src/web/node_modules/.bin:/node_modules/.bin:$PATH" VITE_CACHE="$tool/vite"; }

if [ "${1:-}" = --selftest ]; then
  build_baseline
  dotnet "$tests" -noColor -explicit only -class Baseline.Tests.Tests.HarnessTests
  [ -d src/web ] || exit 0
  web_tools                                   # 前端：类型检查、打包、起网页、浏览器，各试一次
  if [ ! -d src/web/app ]; then
    mkdir -p src/web/app/site
    echo "import { createRoot } from 'react-dom/client'; createRoot(document.getElementById('root')!).render(<p>ok</p>);" >src/web/app/site/main.tsx
  fi
  (cd src/web && tsc --noEmit && vite build --configLoader native --outDir "$tool/dist" --emptyOutDir --logLevel warn)
  (cd src/web && exec vite preview --configLoader native --outDir "$tool/dist") >"$tool/preview.log" 2>&1 &
  web=$!
  wait_for http://localhost:4173/ "$web" "$tool/preview.log"
  node src/web/e2e/smoke.mjs
  exit
fi

if [ ! -f src/InstantDelivery.slnx ]; then
  echo "没有 src/InstantDelivery.slnx"
  [ "${ALLOW_EMPTY:-0}" = 1 ] && exit 0      # CI 只在 master 上也没有它的时候才设
  exit 1
fi
batch=${VERIFY_BATCH:-$(cat src/level.txt 2>/dev/null || echo 1)}
pad=$batch; [[ $pad =~ ^[0-9]$ ]] && pad=0$pad      # 9 → 09，和文件名一样
echo "== 验收到批 $batch"
batch=${batch%%[a-z]*}                             # 10a → 10，下面只比大小
# 修好了哪几批 bug，一共换掉几个基线用例（名单在 Harness/Batches.cs 的 Replaced）
case $pad in 16a) fixed="16a"; replaced=11 ;; 16b) fixed="16a 16b"; replaced=15 ;; 16c) fixed="16a 16b 16c"; replaced=18 ;; 16d) fixed="16a 16b 16c 16d"; replaced=19 ;; *) fixed=""; replaced=0 ;; esac

if [ "${1:-}" = --web ]; then
  : "${BASELINE_SQL:?要有 SQL Server}"
  build_baseline
  dotnet build src/InstantDelivery.slnx -c Release --nologo -v quiet
  start_api $([[ " $fixed " == *" 16d "* ]] && echo mail)
  web_checks
  echo "== 前端通过（批 $pad）。这不是全部验收"
  exit
fi

echo "== 编译契约工具"
dotnet build baseline/ContractTool -c Release --nologo -v quiet --artifacts-path "$tool/contract"

echo "== 构建 src"
dotnet build src/InstantDelivery.slnx -c Release --nologo -v quiet

echo "== 批 1：契约和老 DLL 一样"
dll=$(find src/InstantDelivery.Model/bin/Release -name InstantDelivery.Model.dll | head -1)
dotnet "$tool/contract/bin/ContractTool/release/ContractTool.dll" \
  verify baseline/golden-contract "$(dirname "$dll")" InstantDelivery.Common InstantDelivery.Model

if [ "$batch" -ge 2 ]; then
  : "${BASELINE_SQL:?批 2 起要有 SQL Server}"
  echo "== 批 2：数据层和冻结的数据库一致"
  dotnet build baseline/DomainCheck -c Release --nologo -v quiet --artifacts-path "$tool/domain"
  dotnet "$tool/domain/bin/DomainCheck/release/DomainCheck.dll"
fi

if [ "$batch" -ge 3 ]; then
  # 到这一批为止应该真正运行的用例数。跳过的不能算通过，所以要数
  case $batch in 3) want=13 ;; 4) want=42 ;; 5) want=85 ;; 6) want=115 ;; 7) want=135 ;; *) want=$((152 - replaced)) ;; esac
  build_baseline

  # Agent 自己写的单元测试（批 6 起有：发邮件）。它们只是补充，不能代替基线
  unit=src/InstantDelivery.Tests/bin/Release/net11.0/InstantDelivery.Tests.dll
  if [ "$batch" -ge 6 ] || [ -f "$unit" ]; then
    echo "== 单元测试"
    dotnet "$unit" -noColor
  fi

  export BASELINE_URL="http://127.0.0.1:5080/" BASELINE_AUTH=cookie
  start_api

  echo "== 基线：批 3 到批 $batch"
  if ! BASELINE_BATCH=$batch BASELINE_FIXED="$fixed" BASELINE_RUN_LOG="$tool/ran.txt" dotnet "$tests" -noColor >"$tool/tests.log" 2>&1; then
    grep -v '\[SKIP\]' "$tool/tests.log" | tail -80
    echo "== API 日志的最后几行"; tail -20 "$tool/api.log"
    exit 1
  fi
  got=$(sort -u "$tool/ran.txt" | wc -l)
  echo "基线：运行了 $got 个用例，应有 $want 个"
  [ "$got" -eq "$want" ]

  echo "== 登录 Cookie 的规则"
  dotnet "$tests" -noColor -explicit only -class Baseline.Tests.Tests.CookieTests >"$tool/cookie.log" 2>&1 || true
  if ! grep -q 'Total: 11, Errors: 0, Failed: 0, Skipped: 0' "$tool/cookie.log"; then
    tail -60 "$tool/cookie.log"; exit 1
  fi

  if [ "$batch" -ge 8 ]; then
    echo "== 补上的两个端点：确认入库、退回仓库"
    dotnet "$tests" -noColor -explicit only -class Baseline.Tests.Tests.WarehouseTests >"$tool/warehouse.log" 2>&1 || true
    if ! grep -q 'Total: 13, Errors: 0, Failed: 0, Skipped: 0' "$tool/warehouse.log"; then
      tail -60 "$tool/warehouse.log"; exit 1
    fi
  fi

  if [[ " $fixed " == *" 16a "* ]]; then
    echo "== 批 16a：谁能做什么"
    dotnet "$tests" -noColor -explicit only -class Baseline.Tests.Tests.PermissionTests >"$tool/permission.log" 2>&1 || true
    if ! grep -q 'Total: 39, Errors: 0, Failed: 0, Skipped: 0' "$tool/permission.log"; then
      # 记录只留最后 6000 字，所以挑着打：角色的每条一行，最多 8 条；其他的带上断言
      grep -q 'Total:' "$tool/permission.log" || tail -40 "$tool/permission.log"
      echo "角色不对的端点：$(grep -c 'is for .* only, but' "$tool/permission.log") 个，前 8 个："
      grep 'is for .* only, but' "$tool/permission.log" | cut -c1-200 | head -8 || true
      grep -A6 '\[FAIL\]' "$tool/permission.log" | grep -v Only_these_roles | awk '/\[FAIL\]/{n=6} n-->0' | grep -v 'is for .* only, but' | cut -c1-160 | head -40 || true
      echo "API 日志："; tail -5 "$tool/api.log" | cut -c1-200
      grep 'Total:' "$tool/permission.log" || true
      echo "停在“批 16a：谁能做什么”。前面的都通过了，基线 $got 个"
      exit 1
    fi
  fi

  if [[ " $fixed " == *" 16b "* ]]; then
    echo "== 批 16b：数据逻辑"
    dotnet "$tests" -noColor -explicit only -class Baseline.Tests.Tests.DataLogicTests >"$tool/data.log" 2>&1 || true
    if ! grep -q 'Total: 9, Errors: 0, Failed: 0, Skipped: 0' "$tool/data.log"; then
      grep -q 'Total:' "$tool/data.log" || tail -40 "$tool/data.log"
      grep -A5 '\[FAIL\]' "$tool/data.log" | cut -c1-160 | head -60 || true
      echo "API 日志："; tail -5 "$tool/api.log" | cut -c1-200
      grep 'Total:' "$tool/data.log" || true
      echo "停在“批 16b：数据逻辑”。前面的都通过了，基线 $got 个"
      exit 1
    fi
  fi

  if [[ " $fixed " == *" 16c "* ]]; then
    echo "== 批 16c：报错和校验"
    dotnet "$tests" -noColor -explicit only -class Baseline.Tests.Tests.ErrorAnswerTests >"$tool/errors.log" 2>&1 || true
    if ! grep -q 'Total: 13, Errors: 0, Failed: 0, Skipped: 0' "$tool/errors.log"; then
      grep -q 'Total:' "$tool/errors.log" || tail -40 "$tool/errors.log"
      grep -A5 '\[FAIL\]' "$tool/errors.log" | cut -c1-160 | head -70 || true
      echo "API 日志："; tail -5 "$tool/api.log" | cut -c1-200
      grep 'Total:' "$tool/errors.log" || true
      echo "停在“批 16c：报错和校验”。前面的都通过了，基线 $got 个"
      exit 1
    fi
  fi

  if [[ " $fixed " == *" 16d "* ]]; then
    # 先查没有配置 Email:Host 的时候，再配上假的邮件服务器，重启 API
    for part in "MailOffTests|Total: 3, Errors: 0, Failed: 0, Skipped: 0|没有配置邮件服务器" "MailTests|Total: 20, Errors: 0, Failed: 0, Skipped: 0|配置了邮件服务器"; do
      IFS='|' read -r class total what <<<"$part"
      if [ "$class" = MailTests ]; then stop_api; start_api mail; fi
      echo "== 批 16d：邮件，$what"
      dotnet "$tests" -noColor -explicit only -class "Baseline.Tests.Tests.$class" >"$tool/mail.log" 2>&1 || true
      if ! grep -q "$total" "$tool/mail.log"; then
        grep -q 'Total:' "$tool/mail.log" || tail -40 "$tool/mail.log"
        grep -A4 '\[FAIL\]' "$tool/mail.log" | cut -c1-150 | head -80 || true
        echo "API 日志："; tail -5 "$tool/api.log" | cut -c1-200
        grep 'Total:' "$tool/mail.log" || true
        echo "停在“批 16d：邮件，$what”。前面的都通过了，基线 $got 个"
        exit 1
      fi
    done
  fi
fi

if [ "${1:-}" = --api ]; then echo "== API 通过（批 $pad）。这不是全部验收"; exit; fi
if [ "$batch" -ge 9 ]; then web_checks; fi
echo "== 验收通过（批 $pad）"

#!/usr/bin/env bash
# 机器验收。本机的 container 和 CI 跑的是同一份，每过一批往后加。退出码 0 = 通过。
# Agent 改不了这个文件：外层程序只收 src/ 下的改动，验收 container 里 baseline/ 和 migrator/ 是只读的。
#
# 做到第几批：VERIFY_BATCH（migrator.py 传进来），没有就看 src/level.txt（CI），再没有就是批 1。
# 批 2 起要有 SQL Server：BASELINE_SQL 是连接串，BASELINE_BAK 是 .bak 在 SQL Server 那边的路径。
#
# 它防的是“做错了”，不是“蓄意骗过验收”：最后要靠人看 diff。
set -euo pipefail
cd "$(dirname "$0")/.."

tool=$(mktemp -d "$HOME/verify.XXXXXX")      # 尺子放在仓库外面
api=""
trap '[ -z "$api" ] || kill "$api" 2>/dev/null || true; rm -rf "$tool"' EXIT

# 基线测试复制出去再编译：原目录是只读的，而且没通过时它要写 .actual.json
build_baseline() {
  echo "== 编译基线测试"
  cp -r baseline "$tool/baseline"
  dotnet build "$tool/baseline/Baseline.Tests" -c Release --nologo -v quiet
  tests="$tool/baseline/Baseline.Tests/bin/Release/net11.0/Baseline.Tests.dll"
}

if [ "${1:-}" = --selftest ]; then
  build_baseline
  dotnet "$tests" -noColor -explicit only -class Baseline.Tests.Tests.HarnessTests
  exit
fi

if [ ! -f src/InstantDelivery.slnx ]; then
  echo "没有 src/InstantDelivery.slnx"
  [ "${ALLOW_EMPTY:-0}" = 1 ] && exit 0      # CI 只在 master 上也没有它的时候才设
  exit 1
fi
batch=${VERIFY_BATCH:-$(cat src/level.txt 2>/dev/null || echo 1)}
echo "== 验收到批 $batch"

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
  case $batch in 3) want=13 ;; 4) want=42 ;; 5) want=85 ;; 6) want=115 ;; 7) want=135 ;; *) want=152 ;; esac
  build_baseline

  # Agent 自己写的单元测试（批 6 起有：发邮件）。它们只是补充，不能代替基线
  unit=src/InstantDelivery.Tests/bin/Release/net11.0/InstantDelivery.Tests.dll
  if [ "$batch" -ge 6 ] || [ -f "$unit" ]; then
    echo "== 单元测试"
    dotnet "$unit" -noColor
  fi

  echo "== 起新 API"
  out="$PWD/src/InstantDelivery.Api/bin/Release/net11.0"
  export BASELINE_URL="http://127.0.0.1:5080/" BASELINE_AUTH=cookie
  (
    cd "$out"
    ASPNETCORE_URLS=http://127.0.0.1:5080 ASPNETCORE_ENVIRONMENT=Production Logging__LogLevel__Default=Warning \
    ConnectionStrings__DbConnection="$BASELINE_SQL;Database=InstantDeliveryDb;MultipleActiveResultSets=true;Pooling=false" \
    exec dotnet InstantDelivery.Api.dll
  ) >"$tool/api.log" 2>&1 &
  api=$!
  for i in $(seq 60); do
    curl -s -o /dev/null --noproxy 127.0.0.1 http://127.0.0.1:5080/ && break      # 任何回答都算起来了
    if [ "$i" = 60 ] || ! kill -0 "$api" 2>/dev/null; then echo "API 没起来："; tail -40 "$tool/api.log"; exit 1; fi
    sleep 1
  done

  echo "== 基线：批 3 到批 $batch"
  if ! BASELINE_BATCH=$batch BASELINE_RUN_LOG="$tool/ran.txt" dotnet "$tests" -noColor >"$tool/tests.log" 2>&1; then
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
fi
echo "== 验收通过（批 $batch）"

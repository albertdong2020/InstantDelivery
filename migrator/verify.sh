#!/usr/bin/env bash
# 机器验收。本机的 container 和 CI 跑的是同一份，每过一批往后加。退出码 0 = 通过。
# Agent 改不了这个文件：外层程序只收 src/ 下的改动，验收 container 里 baseline/ 和 migrator/ 是只读的。
#
# 它防的是“做错了”，不是“蓄意骗过验收”：最后要靠人看 diff。
set -euo pipefail
cd "$(dirname "$0")/.."

if [ ! -f src/InstantDelivery.slnx ]; then
  echo "没有 src/InstantDelivery.slnx"
  [ "${ALLOW_EMPTY:-0}" = 1 ] && exit 0      # CI 只在 master 上也没有它的时候才设
  exit 1
fi

# 尺子先做好，放在仓库外面，再去碰要量的东西
echo "== 编译契约工具"
tool=$(mktemp -d "$HOME/contract-tool.XXXXXX")
dotnet build baseline/ContractTool -c Release --nologo -v quiet --artifacts-path "$tool"

echo "== 构建 src"
dotnet build src/InstantDelivery.slnx -c Release --nologo -v quiet

echo "== 批 1：契约和老 DLL 一样"
dll=$(find src/InstantDelivery.Model/bin/Release -name InstantDelivery.Model.dll | head -1)
dotnet "$tool/bin/ContractTool/release/ContractTool.dll" \
  verify baseline/golden-contract "$(dirname "$dll")" InstantDelivery.Common InstantDelivery.Model

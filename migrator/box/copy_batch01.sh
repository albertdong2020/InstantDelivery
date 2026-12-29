#!/usr/bin/env bash
# 批 1 的参考解：把 .cs 原样复制过来（不是 UTF-8 的转成 UTF-8），写两个新的工程文件。
# 两个用处：gate（测验收本身）和 --fake copy（假模型，$0 走完整条流水线）。
set -euo pipefail
cd /work
for p in Common Model; do
  mkdir -p "src/InstantDelivery.$p"
  (cd "InstantDelivery.$p" && find . -name '*.cs' -not -path './Properties/*' -not -path './bin/*' -not -path './obj/*' \
     -exec cp --parents {} "../src/InstantDelivery.$p/" \;)
done
# 老代码里有几个文件是 Windows-1250 编码：新文件一律转成 UTF-8
find src -name '*.cs' | while read -r f; do
  iconv -f UTF-8 -t UTF-8 "$f" >/dev/null 2>&1 && continue
  iconv -f WINDOWS-1250 -t UTF-8 "$f" > /tmp/converted && cat /tmp/converted > "$f"
done
cat > src/InstantDelivery.Common/InstantDelivery.Common.csproj <<'X'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
  </PropertyGroup>
</Project>
X
cat > src/InstantDelivery.Model/InstantDelivery.Model.csproj <<'X'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <CopyLocalLockFileAssemblies>true</CopyLocalLockFileAssemblies>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Newtonsoft.Json" Version="13.0.4" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\InstantDelivery.Common\InstantDelivery.Common.csproj" />
  </ItemGroup>
</Project>
X
cat > src/InstantDelivery.slnx <<'X'
<Solution>
  <Project Path="InstantDelivery.Common/InstantDelivery.Common.csproj" />
  <Project Path="InstantDelivery.Model/InstantDelivery.Model.csproj" />
</Solution>
X

# 迁移 Agent、keyproxy、验收共用的镜像：.NET 11 SDK + Claude Agent SDK。
# 构建时有网络；运行时只在 --internal 网络里，出网只有 keyproxy 放行的 api.nuget.org。
FROM mcr.microsoft.com/dotnet/sdk:11.0

RUN apt-get update \
 && apt-get install -y --no-install-recommends python3 python3-venv curl ca-certificates ripgrep \
 && rm -rf /var/lib/apt/lists/*

# Linux wheel 自带 Claude Code CLI，不需要 Node
RUN python3 -m venv /opt/py \
 && /opt/py/bin/pip install --no-cache-dir "claude-agent-sdk==0.2.205" "aiohttp>=3.13,<4"
ENV PATH="/opt/py/bin:${PATH}"

# 批 2 用 dotnet ef 生成迁移
RUN dotnet tool install dotnet-ef --version 11.0.1 --tool-path /opt/ef && /opt/ef/dotnet-ef --version
ENV PATH="/opt/ef:${PATH}"

# Ubuntu 镜像里 uid 1000 可能已经有人（ubuntu 用户），有就用现成的
RUN getent passwd 1000 || useradd --create-home --uid 1000 agent
COPY box/ /opt/agent/
USER 1000:1000
WORKDIR /work

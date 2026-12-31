# 迁移 Agent、keyproxy、验收共用的镜像：.NET 11 SDK + Claude Agent SDK + Node 和前端的依赖。
# 构建时有网络；运行时只在 --internal 网络里，出网只有 keyproxy 放行的 api.nuget.org。
FROM node:24-slim AS node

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

# 批 9 起的前端。依赖装在根目录的 /node_modules：Node 从 /work/src/web 一层层往上，总会找到这里，
# Agent 的工作目录里就不用有 node_modules。web 是 migrator.py build 传进来的 src/web 目录。
COPY --from=node /usr/local/bin/node /usr/local/bin/node
COPY --from=node /usr/local/lib/node_modules /usr/local/lib/node_modules
RUN ln -s ../lib/node_modules/npm/bin/npm-cli.js /usr/local/bin/npm
COPY --from=web package.json package-lock.json /opt/web/
ENV PLAYWRIGHT_BROWSERS_PATH=/opt/pw-browsers
RUN cd /opt/web && npm ci --ignore-scripts --no-audit --no-fund && mv node_modules /node_modules \
 && /node_modules/.bin/playwright install --with-deps --only-shell chromium \
 && node --version && rm -rf /root/.npm /var/lib/apt/lists/*

# Ubuntu 镜像里 uid 1000 可能已经有人（ubuntu 用户），有就用现成的
RUN getent passwd 1000 || useradd --create-home --uid 1000 agent
COPY box/ /opt/agent/
USER 1000:1000
WORKDIR /work

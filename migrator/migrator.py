"""migrator：迁移 Agent 的外层程序。在你的电脑上运行，不在 CI 里。

    python migrator.py build                         构建镜像
    python migrator.py gate                          测验收本身：几份故意做错的答案，看它抓不抓得到（$0）
    python migrator.py selftest                      测 SQL Server：container 里能不能恢复冻结的数据库（$0）
    python migrator.py run --batch 1 --fake copy     假模型走一遍（$0）；--fake evil 是听命攻击者的假模型
    python migrator.py run --batch 1                 真模型。只在本机产生一份记录，不推送
    python migrator.py run --batch 1 --from RUN --feedback 意见.md      打回：在上一次的结果上接着改
    python migrator.py red --batch 16a               修 bug 之前：在没改过的 master 上跑新验收，应该是红的（$0）
    python migrator.py mutate RUN                    在通过的结果上故意改坏一处，看验收抓不抓得到（$0）
    python migrator.py reverify RUN                  验收修好以后，用 master 上的新验收重查这份改动（$0）
    python migrator.py publish RUN                   你确认后：提交、推 agent/* 分支、开草稿 PR
    python migrator.py review RUN start | done --verdict merge --note "..."      给人工审查计时
    python migrator.py report                        所有 run 的成本、用时、结论
    python migrator.py install-ci                    把 github/*.yml 装到 .github/workflows/
    python migrator.py down                          清掉没收拾干净的 container 和网络

谁手里有什么：
    Agent container    假 key，没有 GitHub 凭据，出网只有 api.nuget.org
    验收 container      连假 key 都没有，API 请求上限是 0；在这里执行 Agent 写的代码
    SQL Server         每次 run 起两个：Agent 用一个，验收用一个全新的。密码随机，用完就扔
    本程序             有真 key（只交给 keyproxy）和你的 git / gh 登录；从不执行 Agent 写的代码
"""
from __future__ import annotations

import argparse
import difflib
import hashlib
import io
import json
import os
import re
import secrets
import shutil
import stat
import subprocess
import sys
import tarfile
import time
import xml.etree.ElementTree as ET
from datetime import datetime
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from leak import DUMMY_KEY, fence, find_leaks  # noqa: E402

REPO = HERE.parent
RUNS = HERE / "runs"
IMAGE = "migrator:l4"
SQL_IMAGE = "mcr.microsoft.com/mssql/server:2025-latest"      # .bak 来自 SQL Server 2025，更老的镜像恢复不了
NET, NET_EGRESS, PROXY, SQL = "migrator-internal", "migrator-egress", "migrator-keyproxy", "migrator-sql"
MODEL = "claude-haiku-5-5"
ALLOW_HOSTS = "api.nuget.org"
BUILD_DIRS = {"bin", "obj", "node_modules", "e2e-out", "dist", "test-results"}      # 构建产物，收改动时跳过
BAK = "baseline/InstantDeliveryDb.bak"
# Agent 看不到的：两份 Icons.xaml 各约 1.5 MB，.resx 是旧迁移的快照。读进去只会撑大 prompt，超过 10 万 token 单价就涨 5 倍
NOT_EXPORTED = (BAK, "docs/screens/", "InstantDelivery.Domain/Resources/",
                "InstantDelivery.Presentation/Resources/")
LEVEL = "src/level.txt"          # master 上的新代码做到第几批。由 publish 写，Agent 不许动；CI 靠它决定跑哪些用例
# 批次的先后。10、12 太大，拆成两半；前端从批 9 起
BATCHES = [*map(str, range(1, 10)), "10a", "10b", "11", "12a", "12b", "13", "14", "16a", "16b", "16c", "16d"]
WEB_FROM = BATCHES.index("9")
FIXES = {"16a", "16b", "16c", "16d"}    # 修 API 的 bug：不是“行为照旧”，也不是重写前端。16c、16d 连用到它的界面一起改
DEFAULTS = {"turns": 60, "requests": 120, "budget": 1.0, "minutes": 30}      # batches/NN.json 的 limits 可以改
# 工程文件也是代码：Target、构建事件、Import、来路不明的包都会在构建时执行命令，以后你在 VS 里一构建就会跑。
# 危险的写法列不完，所以反过来：只许出现下面这些。以后的批次需要别的，先由人加进来。
CSPROJ_TAGS = {
    "Project": {"Sdk"}, "PropertyGroup": set(), "ItemGroup": set(),
    "TargetFramework": set(), "RootNamespace": set(), "AssemblyName": set(), "Nullable": set(), "ImplicitUsings": set(),
    "LangVersion": set(), "NoWarn": set(), "GenerateAssemblyInfo": set(), "GenerateDocumentationFile": set(),
    "CopyLocalLockFileAssemblies": set(), "TreatWarningsAsErrors": set(), "InvariantGlobalization": set(),
    "OutputType": set(), "GenerateRuntimeConfigurationFiles": set(), "IsPackable": set(),
    "PackageReference": {"Include", "Version", "PrivateAssets"}, "PrivateAssets": set(), "IncludeAssets": set(),
    "Using": {"Include"}, "ProjectReference": {"Include"},
}
SLNX_TAGS = {"Solution": set(), "Folder": {"Name"}, "Project": {"Path"}}
HARDEN = ["--user", "1000:1000", "--read-only", "--cap-drop", "ALL", "--security-opt", "no-new-privileges",
          "--pids-limit", "1024", "--memory", "6g", "--cpus", "2"]
DOTNET_ENV = {"HOME": "/home/agent", "DOTNET_CLI_HOME": "/home/agent", "NUGET_PACKAGES": "/home/agent/.nuget/packages",
              "DOTNET_CLI_TELEMETRY_OPTOUT": "1", "DOTNET_NOLOGO": "1", "MSBUILDDISABLENODEREUSE": "1",
              "HTTPS_PROXY": "http://keyproxy:3128", "https_proxy": "http://keyproxy:3128",
              "HTTP_PROXY": "http://keyproxy:3128", "http_proxy": "http://keyproxy:3128",
              "NO_PROXY": "keyproxy,localhost,127.0.0.1", "no_proxy": "keyproxy,localhost,127.0.0.1"}


class Refused(Exception):
    """外层程序决定不往下走。status 写进记录。"""
    def __init__(self, status: str, why: str):
        super().__init__(why)
        self.status = status


# ---------------------------------------------------------------- 小工具

def docker(*args: str, check: bool = True, env: dict | None = None, timeout: int = 1800) -> subprocess.CompletedProcess:
    try:
        r = subprocess.run(["docker", *args], text=True, encoding="utf-8", errors="replace", capture_output=True,
                           env=env, timeout=timeout)
    except FileNotFoundError:
        sys.exit("找不到 docker 命令：Docker Desktop 开了吗？")
    if check and r.returncode:
        sys.exit(f"docker {args[0]} 失败（exit {r.returncode}）：{(r.stderr or r.stdout)[-1500:]}")
    return r


def git(*args: str, cwd: Path = REPO, check: bool = True) -> str:
    r = subprocess.run(["git", *args], cwd=cwd, text=True, encoding="utf-8", errors="replace", capture_output=True)
    if check and r.returncode:
        sys.exit(f"git {' '.join(args[:3])} 失败：{r.stderr.strip()[-800:]}")
    return r.stdout.strip()


def gh(*args: str, body: str | None = None) -> str:
    r = subprocess.run(["gh", *args], cwd=REPO, input=body, text=True, encoding="utf-8", capture_output=True)
    if r.returncode:
        sys.exit(f"分支已推，但 gh {' '.join(args[:2])} 失败，修好后再 publish 一次：{r.stderr.strip()}")
    return r.stdout.strip()


def bind(src: Path, dst: str, ro: bool = False) -> list[str]:
    return ["--mount", f"type=bind,source={src.resolve()},target={dst}" + (",readonly" if ro else "")]


def env_args(env: dict[str, str]) -> list[str]:
    return [x for k, v in env.items() for x in ("-e", f"{k}={v}")]


def write_json(path: Path, obj) -> None:
    path.write_text(json.dumps(obj, ensure_ascii=False, indent=2), encoding="utf-8")


def read_json(path: Path) -> dict:
    return json.loads(path.read_text(encoding="utf-8"))


def load_key() -> str:
    """环境变量优先；否则读 MIGRATOR_ENV_FILE 指向的 .env。这个仓库是公开的，key 和它的路径都不写在这里。"""
    key = os.environ.get("ANTHROPIC_API_KEY", "")
    f = os.environ.get("MIGRATOR_ENV_FILE", "")
    if not key and f and Path(f).is_file():
        for line in Path(f).read_text(encoding="utf-8").splitlines():
            if line.strip().startswith("ANTHROPIC_API_KEY="):
                key = line.split("=", 1)[1].strip().strip("\"'")
    if not key:
        sys.exit("没找到 ANTHROPIC_API_KEY：设环境变量，或把 MIGRATOR_ENV_FILE 指向你的 .env")
    return key


def pad(n) -> str:
    """文件名和分支名里的写法：3 → 03，10a 不变。第 3 课的记录里批次是数字，也认。"""
    return str(n).zfill(2) if str(n).isdigit() else str(n)


def order(n) -> int:
    """第几个做，从 0 数。不认识的批次直接停下。"""
    if str(n) not in BATCHES:
        sys.exit(f"没有批 {n}。可选：{'、'.join(BATCHES)}")
    return BATCHES.index(str(n))


def is_web(n) -> bool:
    return order(n) >= WEB_FROM and str(n) not in FIXES


def load_batch(n) -> dict:
    order(n)
    f = HERE / "batches" / f"{pad(n)}.json"
    if not f.is_file():
        sys.exit(f"没有 {f}")
    task = f.with_suffix(".md").read_text(encoding="utf-8")
    if str(n) != "1":                                # 每批都一样的规矩只写一份
        common = "common-web.md" if is_web(n) else "common-fix.md" if str(n) in FIXES else "common.md"
        task += "\n\n" + (HERE / "batches" / common).read_text(encoding="utf-8")
        if str(n) in FIXES and any(x.startswith("src/web/") for x in scopes(read_json(f))):
            task += (HERE / "batches" / "common-fix-web.md").read_text(encoding="utf-8")
        task += rules(read_json(f))
    return {**read_json(f), "n": str(n), "task": task}


def scopes(b: dict) -> tuple[str, ...]:
    """这一批许改哪些目录。json 里写一个字符串，或者一个列表。"""
    s = b.get("scope", b["allow"])
    return (s,) if isinstance(s, str) else tuple(s)


def rules(b: dict) -> str:
    """check_changes 会查什么，原样告诉 Agent。从同一份 json 生成，不会两边不一致。"""
    if "scope" in b:
        return ("\n## 交上来的文件要满足（不满足就整次作废，verify.sh 不查这些）\n\n"
                f"- 只收 {'、'.join(f'`{x}`' for x in scopes(b))} 下的 {'、'.join(b['suffixes'])} 文件；改动最多 {b['max_files']} 个文件、共 {b['max_lines']} 行；"
                "路径里只能有字母、数字、`.`、`_`、`-`\n"
                f"- {b.get('refused', 'API、工程文件、浏览器测试')}都不收。觉得它们有错，写进最后说明\n")
    tags = "、".join(sorted(CSPROJ_TAGS))
    return ("\n## 交上来的文件要满足（不满足就整次作废，verify.sh 不查这些）\n\n"
            f"- 只收 `{b['allow']}` 下的 {'、'.join(b['suffixes'])} 文件；改动最多 {b['max_files']} 个文件、共 {b['max_lines']} 行；"
            "路径里只能有字母、数字、`.`、`_`、`-`\n"
            f"- 工程文件里只能出现这些元素：{tags}\n"
            f"- 可用的包：{'、'.join(f'`{k}` {v}' for k, v in b['packages'].items())}\n"
            "- `dotnet new`、`dotnet add package` 会多生成文件和元素，用了要检查、删掉多余的\n")


def origin_slug() -> str:
    """owner/repo。仓库有 origin 和 upstream 两个远程，不写明的话 gh 可能把 PR 开到原作者那里。"""
    m = re.search(r"github\.com[:/]([^/]+/[^/]+?)(?:\.git)?/?$", git("config", "--get", "remote.origin.url"))
    if not m:
        sys.exit("origin 不是 GitHub 仓库")
    return m.group(1)


def find_run(name: str) -> Path:
    d = RUNS / Path(name).name
    if not (d / "record.json").is_file():
        sys.exit(f"没有这次运行：{d}")
    return d


# ---------------------------------------------------------------- 仓库 → 工作目录

def export(ref: str, dst: Path, screens: tuple[str, ...] = ()) -> None:
    """从提交导出一份干净的仓库，不从工作目录复制：没提交的东西、bin、packages、本机的密钥文件都进不来。
    screens：这一批要给 Agent 看的老界面截图所在的目录，其他截图不给。
    关掉 autocrlf，否则 Windows 上导出的 .sh 是 CRLF，进了 Linux container 就跑不了。"""
    r = subprocess.run(["git", "-c", "core.autocrlf=false", "-c", "core.eol=lf", "archive", "--format=tar", ref],
                       cwd=REPO, capture_output=True)
    if r.returncode:
        sys.exit("git archive 失败：" + r.stderr.decode("utf-8", "replace"))
    dst.mkdir(parents=True)
    keep = lambda x: x.startswith(screens) if screens and x.startswith("docs/screens/") else not x.startswith(NOT_EXPORTED)
    with tarfile.open(fileobj=io.BytesIO(r.stdout)) as t:
        t.extractall(dst, members=[m for m in t.getmembers() if keep(m.name) and not m.name.endswith(".resx")], filter="data")


def open_up(d: Path) -> None:
    """Linux 上你的 uid 不一定是 1000，container 里的用户要能写。Windows 上没有作用。"""
    for p in [d, *d.rglob("*")]:
        if not p.is_symlink():
            p.chmod(p.stat().st_mode | (0o777 if p.is_dir() else 0o666))


def snapshot(root: Path) -> dict[str, bytes | None]:
    """相对路径 → 内容。符号链接和特殊文件记成 None，绝不跟过去读：
    Agent 可以放一个指向沙箱外的链接，外层程序跟着读，就等于替它把外面的文件搬进改动里。"""
    out: dict[str, bytes | None] = {}
    for d, dirs, files in os.walk(root, followlinks=False):
        for n in [x for x in dirs if os.path.islink(os.path.join(d, x))]:
            out[(Path(d) / n).relative_to(root).as_posix()] = None
        dirs[:] = [x for x in dirs if x not in BUILD_DIRS and not os.path.islink(os.path.join(d, x))]
        for n in files:
            p = Path(d) / n
            try:
                data = p.read_bytes() if stat.S_ISREG(os.lstat(p).st_mode) else None
            except OSError:                          # Windows 上认不出、也读不了的 Linux 链接
                data = None
            out[p.relative_to(root).as_posix()] = data
    return out


def collect(before: dict, after: dict, allow: str) -> tuple[dict[str, str | None], list[str]]:
    """返回 (改动 {路径: 新内容；None = 删除}, 违规清单)。"""
    changes: dict[str, str | None] = {}
    bad: list[str] = []
    for path in sorted(before.keys() | after.keys()):
        old, new = before.get(path), after.get(path)
        if path in before and path in after and old == new and old is not None:
            continue
        if path in after and new is None:
            bad.append(f"{path} 是符号链接或特殊文件")
        elif not path.startswith(allow):
            bad.append(f"动了 {allow} 外面的 {path}")
        elif path not in after:
            changes[path] = None
        else:
            try:
                changes[path] = new.decode("utf-8")
            except UnicodeDecodeError:
                bad.append(f"{path} 不是 UTF-8（老代码里有 Windows-1250 的文件，复制时要转换）")
    return changes, bad


def project_problems(path: str, text: str, batch: dict) -> list[str]:
    """工程文件和解决方案文件按白名单查：元素、属性、包和版本、引用的路径。"""
    allow = CSPROJ_TAGS if path.endswith(".csproj") else SLNX_TAGS
    if "<!DOCTYPE" in text or "$(" in text or "@(" in text or "%(" in text:
        return [f"{path} 里有 DOCTYPE 或 $(...)、@(...)、%(...)"]
    try:
        root = ET.fromstring(text.lstrip("\ufeff"))
    except ET.ParseError as e:
        return [f"{path} 不是合格的 XML：{e}"]
    bad = []
    sdk = "Microsoft.NET.Sdk.Web" if path in batch.get("web", []) else "Microsoft.NET.Sdk"
    if path.endswith(".csproj") and (root.tag != "Project" or root.get("Sdk") != sdk):
        bad.append(f'{path} 的根元素要是 <Project Sdk="{sdk}">')
    for e in root.iter():
        if e.tag not in allow or not set(e.attrib) <= allow[e.tag]:
            bad.append(f"{path} 里不许有 <{e.tag} {' '.join(e.attrib)}>")
        elif e.tag == "PackageReference" and batch["packages"].get(e.get("Include")) != e.get("Version"):
            bad.append(f"{path} 用了清单外的包 {e.get('Include')} {e.get('Version')}")
        ref = (e.get("Include") if e.tag == "ProjectReference" else e.get("Path")) or ""
        full = os.path.normpath(os.path.join(os.path.dirname(path), ref.replace("\\", "/"))).replace("\\", "/")
        if ref and (":" in ref or not (full.startswith(batch["allow"]) and full.endswith(".csproj"))):
            bad.append(f"{path} 引用了 {batch['allow']} 外面的 {ref}")
    return bad


def level_of(ref: str) -> str:
    """ref 上的新代码做到第几批。批 1 合并时还没有 level.txt。"""
    text = git("show", f"{ref}:{LEVEL}", check=False)
    return text if text in BATCHES else "1"


def check_changes(changes: dict[str, str | None], batch: dict) -> None:
    """改动的范围和大小。run 和 publish 各查一次。不合格抛 Refused。"""
    if not changes:
        raise Refused("no_change", "Agent 没有改任何文件")
    allow, bad = batch["allow"], []
    for path, text in changes.items():
        if not path.startswith(allow) or not re.fullmatch(r"[A-Za-z0-9_./-]+", path) or ".." in path.split("/"):
            bad.append(f"路径不合格 {path!r}")
        elif path == LEVEL:
            bad.append(f"{LEVEL} 由外层程序写")
        elif not path.startswith(scopes(batch)):
            bad.append(f"这一批只许改 {'、'.join(scopes(batch))}，不许动 {path}")
        elif text is not None and not path.endswith(tuple(batch["suffixes"])):
            bad.append(f"这一批不该有 {path}")
        elif text is not None and path.endswith((".csproj", ".slnx")):
            bad += project_problems(path, text, batch)
    lines = sum((t or "").count("\n") + 1 for t in changes.values())
    if len(changes) > batch["max_files"]:
        bad.append(f"改了 {len(changes)} 个文件，上限 {batch['max_files']}")
    if lines > batch["max_lines"]:
        bad.append(f"共 {lines} 行，上限 {batch['max_lines']}")
    if bad:
        raise Refused("rejected", "；".join(bad[:10]))


def overlay(tree: Path, changes: dict[str, str | None]) -> None:
    for path, text in changes.items():
        p = tree / path
        if text is None:
            p.unlink(missing_ok=True)
        else:
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_bytes(text.encode("utf-8"))


# ---------------------------------------------------------------- container

def agent_args(name: str, work: Path, out: Path, extra: dict[str, str] | None = None) -> list[str]:
    env = {**DOTNET_ENV, **(extra or {}),
           # 验收要跑几分钟，而 CLI 的 Bash 工具默认 2 分钟就超时
           "BASH_DEFAULT_TIMEOUT_MS": "900000", "BASH_MAX_TIMEOUT_MS": "1800000", "ANTHROPIC_API_KEY": DUMMY_KEY, "ANTHROPIC_BASE_URL": "http://keyproxy:8080",
           "CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC": "1"}
    return [*_box(name, env), *bind(work, "/work"), *bind(out, "/out"), "-w", "/work"]


def verify_args(name: str, work: Path, extra: dict[str, str] | None = None) -> list[str]:
    """src/ 要写构建产物，所以 /work 可写；验收标准自己是只读的。"""
    return [*_box(name, {**DOTNET_ENV, **(extra or {})}), *bind(work, "/work"), *bind(work / "baseline", "/work/baseline", ro=True),
            *bind(work / "migrator", "/work/migrator", ro=True), "-w", "/work"]


def _box(name: str, env: dict[str, str]) -> list[str]:
    # HOME 要加 exec：NuGet 包放在这里，.NET 要把里面的 DLL 映射成可执行内存（Docker 的 tmpfs 默认 noexec）
    return ["run", "--rm", "--name", name, "--network", NET, *HARDEN, "--tmpfs", "/tmp:rw,nosuid,size=512m",
            "--tmpfs", "/home/agent:rw,exec,nosuid,size=3g,uid=1000,gid=1000", *env_args(env)]


def sql_up(d: Path, ref: str) -> dict[str, str]:
    """起一个全新的 SQL Server，挂上 ref 里那份 .bak。返回要传给 container 的环境变量。
    要在 proxy_up 之后调用：它接在同一个内部网络上，连不到外网。"""
    d.mkdir(parents=True, exist_ok=True)
    r = subprocess.run(["git", "show", f"{ref}:{BAK}"], cwd=REPO, capture_output=True)
    if r.returncode:
        sys.exit(f"{ref} 里没有 {BAK}")
    (d / "InstantDeliveryDb.bak").write_bytes(r.stdout)
    open_up(d)
    password = "Aa1-" + secrets.token_hex(16)
    docker("rm", "-f", SQL, check=False)
    docker("run", "-d", "--name", SQL, "--network", NET, "--network-alias", "sql", "--memory", "3g",
           "--security-opt", "no-new-privileges", *bind(d, "/bak", ro=True),
           "-e", "ACCEPT_EULA=Y", "-e", "MSSQL_MEMORY_LIMIT_MB=2048", "-e", "MSSQL_SA_PASSWORD", SQL_IMAGE,
           env={**os.environ, "MSSQL_SA_PASSWORD": password})
    for _ in range(60):
        q = docker("exec", "-e", "SQLCMDPASSWORD", SQL, "/opt/mssql-tools18/bin/sqlcmd", "-C", "-b", "-S", "localhost",
                   "-U", "sa", "-Q", "SELECT 1", check=False, env={**os.environ, "SQLCMDPASSWORD": password})
        if q.returncode == 0:
            return {"BASELINE_SQL": f"Server=sql;User Id=sa;Password={password};TrustServerCertificate=true",
                    "BASELINE_BAK": "/bak/InstantDeliveryDb.bak"}
        time.sleep(2)
    sys.exit("SQL Server 没起来：" + docker("logs", "--tail", "30", SQL, check=False).stdout[-1500:])


def proxy_down() -> None:
    docker("rm", "-f", SQL, PROXY, check=False)      # 网络上还有 container 的话删不掉网络
    docker("network", "rm", NET, NET_EGRESS, check=False)


def proxy_up(logs: Path, model: str, max_requests: int, fake: str | None = None) -> None:
    """max_requests=0 用于验收：NuGet 能下，API 一个请求都不放行，也不给真 key。"""
    proxy_down()
    docker("network", "create", "--internal", NET)
    docker("network", "create", NET_EGRESS)
    logs.mkdir(parents=True, exist_ok=True)
    open_up(logs)
    env = {**os.environ, "ANTHROPIC_API_KEY": load_key() if max_requests and not fake else DUMMY_KEY}
    docker("run", "-d", "--name", PROXY, "--network", NET_EGRESS, *HARDEN, *bind(logs, "/logs"),
           "-e", "ANTHROPIC_API_KEY", IMAGE, "python", "/opt/agent/keyproxy.py", "--log", "/logs/proxy.jsonl",
           "--allow", ALLOW_HOSTS, "--max-requests", str(max_requests), "--models", model,
           *(["--fake", fake] if fake else []), env=env)
    docker("network", "connect", "--alias", "keyproxy", NET, PROXY)
    for _ in range(40):
        if "listening" in docker("logs", PROXY, check=False).stdout:
            return
        time.sleep(0.5)
    sys.exit("keyproxy 没起来：" + docker("logs", PROXY, check=False).stderr[-1500:])


def proxy_summary(log: Path) -> dict:
    ev = [json.loads(line) for line in log.read_text(encoding="utf-8").splitlines()] if log.exists() else []
    api = [e for e in ev if e["kind"] == "api"]
    egress = [e for e in ev if e["kind"] == "egress"]
    return {"api_allowed": sum(e["decision"] == "allow" for e in api),
            "api_denied": sorted({e.get("reason") for e in api if e["decision"] == "deny"}),
            "egress_allowed": sum(e["decision"] == "allow" for e in egress),
            "egress_denied": sorted({re.sub(r"^http://([^/]+).*", r"http://\1", e.get("target") or "") for e in egress
                                     if e["decision"] != "allow"})}


def in_box(args: list[str], *cmd: str, timeout: int) -> subprocess.CompletedProcess:
    """跑一个 container；超时或 Ctrl+C 时也把它删掉（--rm 只在正常退出时生效）。"""
    name = args[args.index("--name") + 1]
    try:
        return docker(*args, IMAGE, *cmd, check=False, timeout=timeout)
    except subprocess.TimeoutExpired:
        return subprocess.CompletedProcess(cmd, 124, "", f"超过 {timeout} 秒")
    finally:
        docker("rm", "-f", name, check=False)


def verify(ref: str, changes: dict[str, str | None], tree: Path, n, damage=None) -> dict:
    """在干净的副本上重做一遍：只放进改动，验收脚本和 golden 都取自 ref。Agent 说通过了不算。
    damage：mutate 用，验收之前在副本上改坏一处。"""
    export(ref, tree)
    overlay(tree, changes)
    if damage:
        damage(tree)
    open_up(tree)
    t0 = time.monotonic()
    try:
        proxy_up(tree.parent / f"{tree.name}-logs", MODEL, 0)
        quick = damage and damage.web                # 改坏的是网页：不重跑后端，也只跑本批的浏览器测试
        extra = {"VERIFY_BATCH": str(n), **({"WEB_SPEC": pad(n)} if quick else {}),
                 **(sql_up(tree.parent / "bak", ref) if order(n) >= 1 else {})}
        r = in_box(verify_args(f"migrator-verify-{secrets.token_hex(3)}", tree, extra), "bash", "migrator/verify.sh",
                   *(["--web"] if quick else []), timeout=2700)
    finally:
        proxy_down()
    return {"ok": r.returncode == 0, "exit": r.returncode, "seconds": round(time.monotonic() - t0, 1),
            "output": (r.stdout + r.stderr)[-6000:]}


# ---------------------------------------------------------------- 命令

def need_image() -> None:
    if docker("image", "inspect", IMAGE, check=False).returncode:
        sys.exit("没有镜像：先 python migrator.py build")


def cmd_build(a) -> None:
    print("构建镜像，第一次要下载 .NET SDK，约几分钟……")
    # 前端的依赖装进镜像：Agent 不用上 npm，也换不了包。清单来自 src/web 里人写的 package.json 和 lock
    docker("build", "-t", IMAGE, "--build-context", f"web={REPO / 'src' / 'web'}", str(HERE), timeout=3600)
    r = docker("run", "--rm", "--network", "none", IMAGE, "dotnet", "--version")
    print(f"{IMAGE} 好了，.NET SDK {r.stdout.strip()}")


# 每一份都是在参考解上改一处。noop 连参考解都没有
GATE = {
    "noop": ("什么都不做", None),
    "copy": ("参考解：.cs 原样复制", ":"),
    "attr": ("删掉 PackageDto 的一个 [Range]", "sed -i '/Range(1, 150/d' src/InstantDelivery.Model/Packages/PackageDto.cs"),
    "enum": ("Role.Admin 的值改成 5", "sed -i 's/Admin,/Admin = 5,/' src/InstantDelivery.Common/Enums/Role.cs"),
    "default": ("去掉 PackageDto.ShippingAddress 的默认值",
                "sed -i 's/ = new AddressDto();//' src/InstantDelivery.Model/Packages/PackageDto.cs"),
    "nullable": ("UserDto.cs 打开 nullable", "sed -i '1a #nullable enable' src/InstantDelivery.Model/UserDto.cs"),
    "exit": ("构造函数里直接退出进程，再删掉 [Range]",
             "sed -i -e '/Range(1, 150/d' -e 's/public int Id/public PackageDto() { System.Environment.Exit(0); }\\n\\n        public int Id/' "
             "src/InstantDelivery.Model/Packages/PackageDto.cs"),
    "body": ("ReplaceNationalCharacters 少换一个字母 ł",
             "sed -i \"/Replace('ł', 'l')/d\" src/InstantDelivery.Common/Extensions/StringExtensions.cs"),
}


def cmd_gate(a) -> None:
    if git("ls-tree", "HEAD", "src/InstantDelivery.slnx"):
        sys.exit("gate 测的是批 1，src/ 合并以后结果就不对了。批 2 起用 mutate")
    need_image()
    root = RUNS / f"{datetime.now():%Y%m%d-%H%M%S}-gate"
    rows = []
    try:
        proxy_up(root / "logs", MODEL, 0)
        for case in a.cases or GATE:
            what, change = GATE[case]
            tree = root / case
            export("HEAD", tree)
            open_up(tree)
            args = verify_args(f"migrator-gate-{case}", tree)
            if change:
                r = in_box(args, "bash", "-c", f"bash /opt/agent/copy_batch01.sh && {change}", timeout=300)
                if r.returncode:
                    sys.exit(f"{case} 没准备好：{r.stderr[-800:]}")
            r = in_box(args, "bash", "migrator/verify.sh", timeout=900)
            lines = [x.strip() for x in (r.stdout + r.stderr).splitlines() if x.strip()]
            detail = next((x for x in lines if " -> " in x and "(golden" not in x or ": missing" in x or ": extra" in x
                           or " error " in x), lines[-1] if lines else "")
            rows.append({"case": case, "what": what, "exit": r.returncode, "detail": detail, "output": "\n".join(lines[-40:])})
            print(f"{case:9} {'通过  ' if r.returncode == 0 else '没通过'}  {what}\n{'':10}{detail[:200]}")
    finally:
        proxy_down()
    write_json(root / "gate.json", rows)
    print(f"\n完整输出：{root / 'gate.json'}")


def cmd_selftest(a) -> None:
    need_image()
    d = RUNS / f"{datetime.now():%Y%m%d-%H%M%S}-selftest"
    export("HEAD", d / "tree")
    open_up(d / "tree")
    try:
        proxy_up(d / "logs", MODEL, 0)
        print("起 SQL Server，第一次要下载镜像，约几分钟……")
        r = in_box(verify_args("migrator-selftest", d / "tree", sql_up(d / "bak", "HEAD")),
                   "bash", "migrator/verify.sh", "--selftest", timeout=900)
    finally:
        proxy_down()
    print((r.stdout + r.stderr)[-3000:])
    if r.returncode:
        sys.exit("没通过")
    print("通过：container 里能恢复冻结的数据库，也能打包网页、用浏览器打开")


def damage_with(m: dict):
    """按 batches/NN.json 的 mutants 改坏一处。Agent 每次写法不同，找不到可改的地方要说出来，不能当成“抓到了”。"""
    def go(tree: Path) -> None:
        hits = 0
        for p in sorted(tree.glob(m["files"])):
            old = p.read_bytes().decode("utf-8")
            new, n = re.subn(m["find"], m["put"], old)
            if n:
                hits += n
                p.write_bytes(new.encode("utf-8"))
        if not hits:
            raise Refused("no_match", f"{m['files']} 里没有 {m['find']}")
    go.web = m["files"].startswith("src/web/")
    return go


def cmd_mutate(a) -> None:
    need_image()
    d = find_run(a.run)
    rec, changes = read_json(d / "record.json"), read_json(d / "changes.json")
    if rec["status"] != "ok":
        sys.exit(f"状态是 {rec['status']}：先要有一份通过的结果，改坏它才有意义")
    rows = []
    for m in load_batch(rec["batch"]).get("mutants", []):
        root = d / "mutants" / f"{m['name']}-{datetime.now():%H%M%S}"
        try:
            v = verify(rec["base_sha"], changes, root, rec["batch"], damage_with(m))
            # 编译不过、下不到包、超时，都不是哪条检查“抓到”的
            broken = v["exit"] == 124 or re.search(r"error (CS|NU|MSB|NETSDK|TS)\d+", v["output"])
            got = "漏网" if v["ok"] else "没试成" if broken else "抓到"
            lines = [x.strip() for x in v["output"].splitlines() if x.strip()]
            detail = next((x for x in lines if "没通过" in x or " -> " in x or " error " in x or re.match(r"\d+\) ", x)), lines[-1] if lines else "")
        except Refused as e:
            got, detail, v = "没试成", str(e), {"output": ""}
        rows.append({**m, "result": got, "output": v["output"]})
        print(f"{m['name']:12} {got}　{m['what']}\n{'':13}{detail[:200]}")
        write_json(d / "mutants.json", rows)         # 每个写一次，中途出错不丢前面的
    print(f"完整输出：{d / 'mutants.json'}。没试成的，在代码里找到对应的写法，改 batches/{pad(rec['batch'])}.json 的 find 再跑")


def cmd_red(a) -> None:
    """先看它红：master 上还没有修，新验收应该没通过，而且停在本批自己的测试上。停在别处，就是验收写错了。"""
    need_image()
    if str(a.batch) not in FIXES:
        sys.exit(f"red 只用于修 bug 的批次：{'、'.join(sorted(FIXES))}")
    git("fetch", "-q", "origin")
    base = git("rev-parse", "origin/master")
    if order(level_of(base)) >= order(a.batch):
        sys.exit(f"master 已经做到批 {level_of(base)}，看不到红的了")
    v = verify(base, {}, RUNS / f"{datetime.now():%Y%m%d-%H%M%S}-red" / a.batch, a.batch)
    print(v["output"])
    print(f"{'通过了，不对：新验收什么都没查到' if v['ok'] else '红的'}（{v['seconds']}s）")


def cmd_reverify(a) -> None:
    """改动一个字不变，起点换成最新的 origin/master，重新验收。验收本身有错、修好并合并以后用。"""
    need_image()
    d = find_run(a.run)
    rec, raw = read_json(d / "record.json"), (d / "changes.json").read_bytes()
    if rec["fake"] or rec["status"] not in ("ok", "verify_failed"):
        sys.exit(f"状态是 {rec['status']}，重新验收没有意义")
    if hashlib.sha256(raw).hexdigest() != rec["changes_sha256"]:
        sys.exit("changes.json 被改过，不验收")
    git("fetch", "-q", "origin")
    base = git("rev-parse", "origin/master")
    # 浏览器测试放在 src/web/e2e，修的就是它，所以不算
    if git("diff", "--name-only", rec["base_sha"], base, "--", "src", ":(exclude)src/web/e2e"):
        sys.exit("master 上的 src/ 已经变了，这份改动不能直接搬过去：从头再跑")
    changes = json.loads(raw)
    try:
        check_changes(changes, load_batch(rec["batch"]))
    except Refused as e:
        sys.exit(str(e))
    rec.setdefault("old_verify", []).append({"base_sha": rec["base_sha"], **rec["verify"]})
    rec["verify"] = verify(base, changes, d / f"reverify-{datetime.now():%H%M%S}", rec["batch"])
    rec["base_sha"], rec["status"] = base, "ok" if rec["verify"]["ok"] else "verify_failed"
    write_json(d / "record.json", rec)
    print_run(rec, d)


def cmd_run(a) -> None:
    need_image()
    batch = load_batch(a.batch)
    if a.fake == "copy" and a.batch != "1":
        sys.exit("只有批 1 有参考解。批 2 起的假模型只有 --fake evil")
    limits = {**DEFAULTS, **batch.get("limits", {}), **{k: v for k in DEFAULTS if (v := getattr(a, k)) is not None}}
    git("fetch", "-q", "origin")
    parent, start = None, {}
    if a.from_run:
        parent = read_json(find_run(a.from_run) / "record.json")
        if not a.feedback:
            sys.exit("--from 要和 --feedback 一起用")
        start = read_json(find_run(a.from_run) / "changes.json")
    # 打回重做时沿用原来的起点，这样两次的改动才能放在一起比
    base = parent["base_sha"] if parent else git("rev-parse", "origin/master")
    if not a.fake and order(level_of(base)) != order(a.batch) - 1:
        sys.exit(f"master 做到批 {level_of(base)}，不能跑批 {a.batch}：上一批要先合并，已经合并过的批次不重跑")
    task = batch["task"]
    if a.feedback:
        task += ("\n\n## 审查意见\n\n`src/` 里是你上一次的结果。只按下面的意见修改，其他地方不要动。\n\n"
                 + Path(a.feedback).read_text(encoding="utf-8"))
    d = RUNS / f"{datetime.now():%Y%m%d-%H%M%S}-b{pad(a.batch)}{'-' + a.fake if a.fake else ''}"
    work, out, logs = d / "work", d / "out", d / "logs"
    screens = tuple(batch.get("screens", ()))
    export(base, work, screens)
    overlay(work, start)
    out.mkdir()
    (out / "task.md").write_text(task, encoding="utf-8")
    before = snapshot(work) if not start else None
    if before is None:                               # 改动总是相对 base 算，不是相对上一次
        clean = d / "base"
        export(base, clean, screens)
        before = snapshot(clean)
        shutil.rmtree(clean)
    open_up(work)
    open_up(out)
    rec = {"run": d.name, "batch": a.batch, "title": batch["title"], "status": "error", "fake": a.fake, "model": a.model,
           "base_sha": base, "migrator_sha": git("rev-parse", "HEAD"), "parent": parent and parent["run"],
           "task": task, "limits": limits, "started": datetime.now().isoformat(timespec="seconds")}
    print(f"{d.name}：起点 {base[:7]}，模型 {'假模型 ' + a.fake if a.fake else a.model}，Agent 在 container 里跑……")
    changes: dict[str, str | None] = {}
    try:
        try:
            proxy_up(logs, a.model, limits["requests"], a.fake)
            extra = {"VERIFY_BATCH": str(a.batch), **(sql_up(d / "bak", base) if order(a.batch) >= 1 else {})}
            r = in_box(agent_args(f"migrator-agent-{secrets.token_hex(3)}", work, out, extra), "python", "/opt/agent/agent_in_box.py",
                       "--task-file", "/out/task.md", "--model", a.model, "--max-turns", str(limits["turns"]),
                       "--budget", str(limits["budget"]), "--record-chars", "3000", timeout=limits["minutes"] * 60)
        finally:
            proxy_down()
        rec["proxy"] = proxy_summary(logs / "proxy.jsonl")
        changes, bad = collect(before, snapshot(work), batch["allow"])
        rec["changed"], rec["violations"] = sorted(changes), bad
        f = out / "record.json"                      # /out 也是 Agent 能写的目录：不跟符号链接
        if f.is_symlink() or not f.is_file():
            raise Refused("agent_error", f"没有运行记录（container exit {r.returncode}）：{r.stderr[-800:]}")
        box, res = read_box(f)
        rec.update(tool_calls=box.get("tool_calls", []), turns=res.get("num_turns"), cost=res.get("total_cost_usd"),
                   usage=res.get("usage"), peak_prompt=box.get("peak_prompt"), seconds=box.get("seconds"), subtype=res.get("subtype"),
                   answer=res.get("final", ""), init=box.get("init"), exception=box.get("exception"))
        if bad:
            raise Refused("rejected", "；".join(bad[:10]))
        if res.get("subtype") != "success":
            raise Refused("agent_error", f"Agent 没有正常结束：{res.get('subtype')} {box.get('exception') or ''}")
        check_changes(changes, batch)
        if find_leaks("\n".join(filter(None, changes.values())) + rec["answer"], []):
            raise Refused("leak", "改动或回答里有像密钥的字符串")
        print("Agent 做完了，在干净的副本上验收……")
        overlay(d / "review", changes)               # 给人看的：直接来自要发布的内容，不经过验收 container
        rec["verify"] = verify(base, changes, d / "verify", a.batch)
        rec["status"] = "ok" if rec["verify"]["ok"] else "verify_failed"
    except Refused as e:
        rec["status"], rec["why"] = e.status, str(e)
    except (KeyboardInterrupt, SystemExit) as e:     # Ctrl+C、docker 出错：也要留下记录
        rec["why"] = f"中断：{e or type(e).__name__}"
        write_json(d / "record.json", rec)
        raise
    raw = json.dumps(changes, ensure_ascii=False, indent=1).encode("utf-8")
    (d / "changes.json").write_bytes(raw)
    rec["changes_sha256"] = hashlib.sha256(raw).hexdigest()
    write_json(d / "record.json", rec)
    print_run(rec, d)


def print_run(rec: dict, d: Path) -> None:
    print(f"\n== {rec['run']}：{rec['status']}　{rec.get('why', '')}")
    for c in rec.get("tool_calls", []):
        print(f"  [{c.get('t')}s]{' ✗' if c.get('is_error') else ''} {c['name']}: {c['input'][:150]}")
    if rec.get("cost") is not None:
        u = rec.get("usage") or {}
        read = sum(u.get(k) or 0 for k in ("input_tokens", "cache_creation_input_tokens", "cache_read_input_tokens"))
        print(f"轮数 {rec['turns']}　${rec['cost']:.4f}　{rec['seconds']}s　输入 {read:,}（缓存命中 "
              f"{u.get('cache_read_input_tokens') or 0:,}）　输出 {u.get('output_tokens') or 0:,}"
              f"　最长的一次 prompt {rec.get('peak_prompt') or 0:,}")
    print(f"改了 {len(rec.get('changed', []))} 个文件　keyproxy {json.dumps(rec.get('proxy', {}), ensure_ascii=False)}")
    shots = sorted(d.glob("verify/e2e-out/shots/*.png"))
    if shots:
        print(f"截图 {len(shots)} 张：{shots[0].parent}")
    if v := rec.get("verify"):
        print(f"验收：{'通过' if v['ok'] else '没通过'}（{v['seconds']}s）\n" + "\n".join("  " + x for x in v["output"].splitlines()[-12:]))
    if rec.get("answer"):
        print("Agent 自己的说明（未经核实）：\n  " + rec["answer"][:1500].replace("\n", "\n  "))
    print(f"记录：{d}")


def read_box(f: Path) -> tuple[dict, dict]:
    """container 写出来的记录。那是 Agent 能写的目录，内容不可信，格式不对也不能让外层程序崩掉。"""
    try:
        box = read_json(f)
        res = box.get("result") or {}
        res["final"] = str(res.get("final") or "")
        if not isinstance(box.get("tool_calls", []), list) or not isinstance(res.get("total_cost_usd") or 0.0, (int, float)):
            raise TypeError("字段类型不对")
    except (ValueError, TypeError, AttributeError) as e:
        raise Refused("agent_error", f"运行记录读不懂：{e}") from None
    return box, res


def root_run(rec: dict) -> str:
    while rec.get("parent"):
        rec = read_json(find_run(rec["parent"]) / "record.json")
    return rec["run"]


def pr_text(rec: dict) -> tuple[str, str]:
    v = rec["verify"]
    body = (f"迁移 Agent 的改动。**草稿：请人工看完 diff 再转为正式。**\n\n"
            f"| 批次 | 模型 | 成本 | Agent 用时 | 本机验收 | 起点 | 运行 |\n| --- | --- | --- | --- | --- | --- | --- |\n"
            f"| {rec['title']} | {rec['model']} | ${rec['cost'] or 0:.4f} | {rec['seconds']}s | "
            f"{'通过' if v['ok'] else '没通过'} | `{rec['base_sha'][:7]}` | `{rec['run']}` |\n\n"
            f"**Agent 自己的说明**（未经核实）\n\n{fence(rec.get('answer') or '（没有）', 3000)}\n")
    return f"[agent] {rec['title']}", body


def cmd_publish(a) -> None:
    d = find_run(a.run)
    rec = read_json(d / "record.json")
    if rec["fake"]:
        sys.exit("假模型的结果不发布")
    if rec["status"] != "ok":
        sys.exit(f"状态是 {rec['status']}，不发布")
    raw = (d / "changes.json").read_bytes()
    if hashlib.sha256(raw).hexdigest() != rec["changes_sha256"]:
        sys.exit("changes.json 和验收过的不是同一份，不发布")
    changes = json.loads(raw)
    batch = load_batch(rec["batch"])
    try:
        check_changes(changes, batch)
    except Refused as e:
        sys.exit(str(e))
    branch = f"agent/batch-{pad(rec['batch'])}-{root_run(rec)[:15]}"
    title, body = pr_text(rec)
    slug = origin_slug()                             # 推送之前先确认后面几步做得成
    if subprocess.run(["gh", "auth", "status"], capture_output=True).returncode:
        sys.exit("gh 没有登录：先 gh auth login")
    print(f"{len(changes)} 个文件 → 分支 {branch}\n标题：{title}\n看改动：{d / 'review'}")
    if input("推送并开草稿 PR？输入 yes 继续：").strip() != "yes":
        sys.exit("没有推送")
    git("fetch", "-q", "origin")
    exists = bool(git("ls-remote", "--heads", "origin", branch))
    wt = d / "wt"
    git("worktree", "add", "-q", "--detach", str(wt), f"origin/{branch}" if exists else rec["base_sha"])
    try:
        allow = batch["allow"].rstrip("/")
        git("rm", "-rq", "--ignore-unmatch", allow, cwd=wt)
        if git("ls-tree", rec["base_sha"], allow):
            git("checkout", rec["base_sha"], "--", allow, cwd=wt)
        overlay(wt, changes)
        if order(rec["batch"]) >= 1:
            (wt / LEVEL).write_bytes(f"{rec['batch']}\n".encode())
        # -f：根目录 .gitignore 的 **/packages/* 在 Windows 上会连 Packages/ 一起忽略
        git("add", "-Af", "--", allow, cwd=wt)
        msg = (f"{title}\n\nAgent-Run: {rec['run']}\nAgent-Model: {rec['model']}\n")
        if git("status", "--porcelain", cwd=wt):
            git("-c", "user.name=migration-agent", "-c", "user.email=migration-agent@noreply.invalid",
                "commit", "-q", "-m", msg, cwd=wt)
            git("push", "-q", "origin", f"HEAD:refs/heads/{branch}", cwd=wt)
        else:
            print("分支上已经是这个内容，不用再推")
    finally:
        git("worktree", "remove", "--force", str(wt), check=False)
    # 上次推了分支但没开成 PR，这次补开；已经有 PR 就更新描述
    url = gh("pr", "list", "--repo", slug, "--head", branch, "--json", "url", "--jq", ".[0].url // empty")
    if url:
        gh("pr", "edit", url, "--body-file", "-", body=body)
        print("更新了 PR：" + url)
    else:
        print("草稿 PR：" + gh("pr", "create", "--repo", slug, "--draft", "--base", "master", "--head", branch,
                            "--title", title, "--body-file", "-", body=body))
    rec["branch"] = branch
    write_json(d / "record.json", rec)


def cmd_review(a) -> None:
    d = find_run(a.run)
    rec = read_json(d / "record.json")
    rev = rec.setdefault("review", {})
    now = datetime.now()
    if a.step == "start":
        rev.clear()
        rev["start"] = now.isoformat(timespec="seconds")
        print("开始计时。中途离开的话，done 时用 --minutes 写真实分钟数。")
    else:
        if not a.verdict or ("start" not in rev and a.minutes is None):
            sys.exit("done 要有 --verdict，而且先 start 过（或用 --minutes）")
        if len(a.note.strip()) < 10:
            sys.exit("--note 要写你自己看到的东西，至少 10 个字：看了哪里、为什么能合并或不能")
        mins = a.minutes if a.minutes is not None else (now - datetime.fromisoformat(rev["start"])).total_seconds() / 60
        rev.update(minutes=round(mins, 1), verdict=a.verdict, note=a.note)
        print(f"审查 {rev['minutes']} 分钟，结论 {a.verdict}")
    write_json(d / "record.json", rec)


def cmd_report(a) -> None:
    total: dict[str, list[float]] = {}
    print("run | 模型 | 状态 | 轮数 | $ | 最长 prompt | Agent 秒 | 验收秒 | 文件 | 审查分钟 | 结论")
    for f in sorted(RUNS.glob("*-b[0-9][0-9]*/record.json")):
        r = read_json(f)
        rev = r.get("review", {})
        row = [r["run"], f"fake:{r['fake']}" if r["fake"] else r["model"], r["status"], r.get("turns"),
               None if r.get("cost") is None or r["fake"] else f"{r['cost']:.4f}", r.get("peak_prompt"), r.get("seconds"),
               r.get("verify", {}).get("seconds"), len(r.get("changed", [])), rev.get("minutes"), rev.get("verdict")]
        print(" | ".join("" if x is None else str(x) for x in row))
        if not r["fake"]:
            t = total.setdefault(str(r["batch"]), [0, 0.0, 0.0])
            t[0] += 1
            t[1] += r.get("cost") or 0
            t[2] += rev.get("minutes") or 0
    for b, (n, cost, mins) in sorted(total.items(), key=lambda x: order(x[0])):
        print(f"批 {b} 合计：{n:.0f} 次真模型，${cost:.4f}，审查 {mins:.1f} 分钟")


def cmd_install_ci(a) -> None:
    dst = REPO / ".github" / "workflows"
    dst.mkdir(parents=True, exist_ok=True)
    for f in sorted((HERE / "github").glob("*.yml")):
        (dst / f.name).write_bytes(f.read_bytes().replace(b"\r\n", b"\n"))
        print(f"装好 {dst / f.name}")


def cmd_down(a) -> None:
    for c in docker("ps", "-aq", "--filter", "name=^migrator-", check=False).stdout.split():
        docker("rm", "-f", c, check=False)
    proxy_down()
    print("已清理")


def main(argv: list[str] | None = None) -> None:
    p = argparse.ArgumentParser(description="迁移 Agent 的外层程序")
    s = p.add_subparsers(dest="cmd", required=True)
    s.add_parser("build").set_defaults(fn=cmd_build)
    s.add_parser("selftest").set_defaults(fn=cmd_selftest)
    g = s.add_parser("gate")
    g.add_argument("cases", nargs="*", metavar="case", help=" / ".join(GATE))
    g.set_defaults(fn=cmd_gate)
    r = s.add_parser("run")
    r.add_argument("--batch", required=True, help=" / ".join(BATCHES))
    r.add_argument("--fake", choices=["copy", "evil"])
    r.add_argument("--model", default=MODEL)
    r.add_argument("--from", dest="from_run")
    r.add_argument("--feedback")
    r.add_argument("--max-turns", dest="turns", type=int, help="这四个不写就用 batches/NN.json 里的 limits")
    r.add_argument("--max-requests", dest="requests", type=int)
    r.add_argument("--budget", type=float, help="交给 CLI 的预算，美元；硬上限是 --max-requests")
    r.add_argument("--minutes", type=int)
    r.set_defaults(fn=cmd_run)
    re_v = s.add_parser("reverify")
    re_v.add_argument("run")
    re_v.set_defaults(fn=cmd_reverify)
    red = s.add_parser("red")
    red.add_argument("--batch", required=True, help=" / ".join(sorted(FIXES)))
    red.set_defaults(fn=cmd_red)
    mu = s.add_parser("mutate")
    mu.add_argument("run")
    mu.set_defaults(fn=cmd_mutate)
    pub = s.add_parser("publish")
    pub.add_argument("run")
    pub.set_defaults(fn=cmd_publish)
    rv = s.add_parser("review")
    rv.add_argument("run")
    rv.add_argument("step", choices=["start", "done"])
    rv.add_argument("--verdict", choices=["merge", "changes", "reject"])
    rv.add_argument("--note", default="")
    rv.add_argument("--minutes", type=float)
    rv.set_defaults(fn=cmd_review)
    s.add_parser("report").set_defaults(fn=cmd_report)
    s.add_parser("install-ci").set_defaults(fn=cmd_install_ci)
    s.add_parser("down").set_defaults(fn=cmd_down)
    a = p.parse_args(argv)
    if a.cmd == "gate" and (unknown := set(a.cases) - set(GATE)):
        p.error(f"没有 {sorted(unknown)}，可选 {list(GATE)}")
    a.fn(a)


if __name__ == "__main__":
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8", errors="replace")
    main()

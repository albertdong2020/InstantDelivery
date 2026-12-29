"""List every endpoint of the old Web API and which client calls it.

Usage:
    python tools/inventory.py            # Markdown table to stdout
    python tools/inventory.py --csv      # CSV, for a spreadsheet

Reads source only; the API does not need to be running.

How a route is found (Web API 2 rules used by this project):
  * [RoutePrefix("X")] on the class + [Route("Y")] on the action -> X/Y
  * no [Route] on the action -> conventional route "{controller}/{id}",
    the HTTP verb comes from the method name prefix (Get/Post/Put/Delete)
  * auth: class-level [Authorize] applies unless the action has [AllowAnonymous];
    [Authorize(Roles = "...")] is shown as the role list
Clients:
  * WPF  = string literals in InstantDelivery.ViewModel/Proxies/*.cs
  * Web  = config.baseUri + '...' in InstantDelivery.Web/App/**/*.js, and
           client.XxxAsync("...") in InstantDelivery.Web/Controllers/*.cs
  C# interpolated strings count too: $"{id}/Employee" is read as {}/Employee
Client matching is by path text, case-insensitive, ignoring {parameters};
a "?" in the result means the script could not decide. Check those by hand.
"""
from __future__ import annotations

import argparse
import csv
import re
import sys
from dataclasses import dataclass, field
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
CONTROLLERS = ROOT / "InstantDelivery.Service" / "Controllers"
WPF_PROXIES = ROOT / "InstantDelivery.ViewModel" / "Proxies"
WEB_APP = ROOT / "InstantDelivery.Web" / "App"
WEB_CONTROLLERS = ROOT / "InstantDelivery.Web" / "Controllers"

VERBS = ("Get", "Post", "Put", "Delete")
ATTR = re.compile(r"^\s*\[(.+)\]\s*$")
METHOD = re.compile(r"^\s*public\s+(?:async\s+)?[\w<>\[\], ]+\s+(\w+)\s*\(")
CLASS = re.compile(r"^\s*public\s+class\s+(\w+)Controller\b")


@dataclass
class Endpoint:
    verb: str
    path: str
    action: str
    auth: str
    where: str
    clients: set[str] = field(default_factory=set)


def parse_attrs(text: str) -> list[str]:
    """'[Route("X"), HttpPost]' -> ['Route("X")', 'HttpPost']"""
    parts, depth, cur = [], 0, ""
    for ch in text:
        if ch == "(":
            depth += 1
        elif ch == ")":
            depth -= 1
        if ch == "," and depth == 0:
            parts.append(cur.strip())
            cur = ""
        else:
            cur += ch
    if cur.strip():
        parts.append(cur.strip())
    return parts


def arg(attr: str) -> str | None:
    m = re.search(r'"([^"]*)"', attr)
    return m.group(1) if m else None


def auth_text(attrs: list[str]) -> str | None:
    for a in attrs:
        if a.startswith("AllowAnonymous"):
            return "anonymous"
        if a.startswith("Authorize"):
            roles = re.search(r'Roles\s*=\s*"([^"]*)"', a)
            return f"roles: {roles.group(1)}" if roles else "logged in"
    return None


def scan_controller(path: Path) -> list[Endpoint]:
    lines = path.read_text(encoding="utf-8-sig").splitlines()
    out: list[Endpoint] = []
    pending: list[str] = []
    prefix = controller = None
    class_auth = "anonymous"
    for no, line in enumerate(lines, 1):
        m = ATTR.match(line)
        if m and not line.strip().startswith("//"):
            pending += parse_attrs(m.group(1))
            continue
        cm = CLASS.match(line)
        if cm:
            controller = cm.group(1)
            for a in pending:
                if a.startswith("RoutePrefix"):
                    prefix = arg(a)
            class_auth = auth_text(pending) or "anonymous"
            pending = []
            continue
        mm = METHOD.match(line)
        if mm and controller:
            name = mm.group(1)
            route = next((arg(a) for a in pending if a.startswith("Route(")), None)
            verb = next((a[4:].upper() for a in pending if a.startswith("Http")), None)
            if verb is None:
                verb = next((v.upper() for v in VERBS if name.startswith(v)), "?")
            if route is not None:
                p = f"{prefix}/{route}" if prefix else route
            elif verb in ("GET", "DELETE") and re.search(r"\(\s*int id\b", line):
                p = f"{controller}/{{id}}"
            else:
                p = controller
            out.append(Endpoint(verb, p, name, auth_text(pending) or class_auth,
                                f"{path.name}:{no}"))
            pending = []
            continue
        if line.strip() and not line.strip().startswith("//"):
            pending = []
    return out


def norm(p: str) -> str:
    p = p.split("?")[0].strip("/").lower()
    return re.sub(r"\{[^}]*\}", "{}", p)


def path_of(literal: str) -> str | None:
    """Path part of a C# string literal, or None if it does not look like a path.

    '{packageId}/Employee' -> '{}/Employee', 'Cost?{queryString}' -> 'Cost'
    """
    p = re.sub(r"\{[^{}]*\}", "{}", literal).split("?")[0]
    if not re.fullmatch(r"(?:[A-Za-z0-9]+|\{\})(?:/(?:[A-Za-z0-9]+|\{\}))*/?", p):
        return None
    # "{}/{}" is the generic URL builder in ServiceProxyBase, not a route
    return p if re.search(r"[A-Za-z]", p) else None


def wpf_paths() -> list[str]:
    """Proxies build URLs from pieces: a base segment per proxy plus relative literals."""
    found = []
    for f in WPF_PROXIES.glob("*.cs"):
        text = f.read_text(encoding="utf-8-sig")
        base = re.search(r'base\(\s*"([^"]+)"', text)
        seg = base.group(1).strip("/") if base else ""
        for raw in re.findall(r'"([^"\n]*)"', text):
            lit = path_of(raw)
            if lit is None or lit == "Bearer" or not (lit[0].isupper() or lit[0] == "{"):
                continue
            if lit.lower() == seg.lower():
                found.append(seg)
            else:
                found.append(f"{seg}/{lit}" if seg else lit)
                found.append(lit)
    return found


def web_paths() -> list[str]:
    found = []
    for f in WEB_APP.rglob("*.js"):
        for lit in re.findall(r"baseUri\s*\+\s*'([^']+)'", f.read_text(encoding="utf-8-sig")):
            found.append(lit)
    # MVC controllers that call the API from the server side
    for f in WEB_CONTROLLERS.glob("*.cs"):
        text = f.read_text(encoding="utf-8-sig")
        for raw in re.findall(r'\bclient\.\w+Async\(\s*\$?"([^"\n]*)"', text):
            lit = path_of(raw)
            if lit:
                found.append(lit)
    return found


def match(eps: list[Endpoint]) -> None:
    wpf = {norm(p) for p in wpf_paths()}
    web = {norm(p) for p in web_paths()}
    for e in eps:
        key = norm(e.path)
        bare = key.replace("/{}", "")
        if key in wpf or bare in wpf:
            e.clients.add("WPF")
        if key in web or bare in web:
            e.clients.add("Web")
        # conventional routes are called as just "Controller" + id, so they
        # cannot be told apart from each other by text alone
        if not e.clients and "/" not in bare:
            e.clients.add("?")


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--csv", action="store_true")
    args = ap.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    eps =[e for f in sorted(CONTROLLERS.glob("*Controller.cs")) for e in scan_controller(f)]
    eps.insert(0, Endpoint("POST", "Token", "(OWIN OAuth)", "anonymous",
                           "App_Start/Startup.Auth.cs"))
    match(eps)
    eps[0].clients |= {"WPF", "Web"}
    if args.csv:
        w = csv.writer(sys.stdout)
        w.writerow(["verb", "path", "action", "auth", "clients", "where"])
        for e in eps:
            w.writerow([e.verb, e.path, e.action, e.auth, " ".join(sorted(e.clients)), e.where])
        return 0
    print("| # | 动词 | 路径 | 方法 | 权限 | 谁在用 | 位置 |")
    print("| --- | --- | --- | --- | --- | --- | --- |")
    for i, e in enumerate(eps, 1):
        who = " ".join(sorted(e.clients)) or "没找到"
        print(f"| {i} | {e.verb} | `{e.path}` | {e.action} | {e.auth} | {who} | {e.where} |")
    unused = sum(1 for e in eps if not e.clients)
    print(f"\n共 {len(eps)} 个端点；两个客户端都没找到调用的 {unused} 个")
    return 0


if __name__ == "__main__":
    sys.exit(main())

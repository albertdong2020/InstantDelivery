"""Project dependency graph of the solution, as a Mermaid diagram.

Usage:
    python tools/depgraph.py

Edges come from <ProjectReference> in each .csproj ("A --> B" means A uses B).
For each project it also prints the main NuGet packages from packages.config,
because those decide how hard a project is to migrate, not just its position.
The order printed at the end is "dependencies first": a project only appears
after everything it references. That is one candidate migration order, not the
answer: the WPF and web projects get rewritten, not ported.
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
KEY_PACKAGES = ("EntityFramework", "Microsoft.AspNet.", "Microsoft.Owin", "Autofac",
                "AutoMapper", "Caliburn", "MahApps", "AngularJS", "xunit", "Moq")


def projects() -> dict[str, Path]:
    sln = (ROOT / "InstantDelivery.sln").read_text(encoding="utf-8-sig")
    found = {}
    for name, rel in re.findall(r'Project\("[^"]+"\)\s*=\s*"([^"]+)",\s*"([^"]+\.csproj)"', sln):
        found[name] = ROOT / rel.replace("\\", "/")
    return found


def references(csproj: Path) -> list[str]:
    text = csproj.read_text(encoding="utf-8-sig")
    return [Path(p.replace("\\", "/")).stem for p in re.findall(r'<ProjectReference Include="([^"]+)"', text)]


def key_packages(csproj: Path) -> list[str]:
    cfg = csproj.parent / "packages.config"
    if not cfg.exists():
        return []
    ids = re.findall(r'id="([^"]+)" version="([^"]+)"', cfg.read_text(encoding="utf-8-sig"))
    return sorted({f"{i} {v}" for i, v in ids if i.startswith(KEY_PACKAGES)})


def topo(graph: dict[str, list[str]]) -> list[str]:
    done: list[str] = []
    seen: set[str] = set()

    def visit(n: str, stack: tuple[str, ...]) -> None:
        if n in stack:
            raise SystemExit(f"cycle: {' -> '.join(stack + (n,))}")
        if n in seen:
            return
        for d in graph.get(n, []):
            visit(d, stack + (n,))
        seen.add(n)
        done.append(n)

    for n in sorted(graph):
        visit(n, ())
    return done


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    projs = projects()
    graph = {n: [r for r in references(p) if r in projs] for n, p in projs.items()}
    short = lambda n: n.replace("InstantDelivery.", "")
    print("```mermaid\nflowchart TD")
    for n, deps in sorted(graph.items()):
        if not deps:
            print(f"    {short(n)}")
        for d in deps:
            print(f"    {short(n)} --> {short(d)}")
    print("```\n")
    print("| 项目 | 引用的项目 | 被几个项目引用 | 关键包 |")
    print("| --- | --- | --- | --- |")
    used_by = {n: sum(n in deps for deps in graph.values()) for n in graph}
    for n in topo(graph):
        pk = "<br>".join(key_packages(projs[n])) or "—"
        print(f"| {short(n)} | {', '.join(map(short, graph[n])) or '—'} | {used_by[n]} | {pk} |")
    print("\n依赖在前的顺序：" + " → ".join(map(short, topo(graph))))
    return 0


if __name__ == "__main__":
    sys.exit(main())

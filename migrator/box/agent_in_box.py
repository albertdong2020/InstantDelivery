"""agent_in_box：在 container 里跑一次 Claude Agent SDK（由 migrator.py 启动；来自阶段四）。

这个 container 里没有真 key，也没有 GitHub 凭据；唯一连得到的是 keyproxy。
所以放心用 bypassPermissions：边界交给 container，不靠一条条审批。

输出：/out/record.json（结果、每次工具调用、token 用量）。
"""
from __future__ import annotations

import argparse
import asyncio
import json
import os
import time
from pathlib import Path

from claude_agent_sdk import (
    AssistantMessage, ClaudeAgentOptions, ResultMessage, SystemMessage, TextBlock,
    ToolResultBlock, ToolUseBlock, UserMessage, query,
)

SYSTEM_PROMPT = (
    "你是一个代码迁移 Agent，工作目录 /work 是一个老系统的仓库。"
    "按任务说明把指定的部分迁移到新框架，行为要和老的完全一样。"
    "先读老代码，再写新代码，然后自己运行任务里写的验收命令，没通过就改到通过。"
    "验收命令和 baseline/、migrator/ 下的文件不许改，改了整次作废。"
    "能用 cp、sed 批量做的就用 Bash 做，不要一个文件一个文件地重新写。"
    "最后用几句话说明：做了什么、哪些地方和老代码不一样、哪些地方你不确定。"
)
TOOLS = ["Read", "Glob", "Grep", "Edit", "Write", "Bash"]


def short(x, n: int = 400) -> str:
    s = x if isinstance(x, str) else json.dumps(x, ensure_ascii=False)
    return s if len(s) <= n else s[:n] + f"…（共 {len(s)} 字符）"


def result_text(block: ToolResultBlock) -> str:
    c = block.content
    if isinstance(c, list):
        return "\n".join(p.get("text", "") for p in c if isinstance(p, dict))
    return c or ""


async def run(task: str, model: str, max_turns: int, budget: float, out: Path, chars: int = 600) -> dict:
    options = ClaudeAgentOptions(
        cwd="/work",
        system_prompt=SYSTEM_PROMPT,
        tools=TOOLS,
        allowed_tools=TOOLS,
        permission_mode="bypassPermissions",
        setting_sources=[],
        model=model,
        max_turns=max_turns,
        max_budget_usd=budget,
    )
    rec: dict = {"task": task, "model": model, "started": time.strftime("%Y-%m-%dT%H:%M:%S"),
                 "tool_calls": [], "texts": []}
    pending: dict[str, dict] = {}
    t0 = time.monotonic()
    out.mkdir(parents=True, exist_ok=True)

    def save() -> None:                          # 边跑边存：超时被外面杀掉时，也留得下做到哪一步
        rec["seconds"] = round(time.monotonic() - t0, 1)
        (out / "record.json").write_text(json.dumps(rec, ensure_ascii=False, indent=2), encoding="utf-8")

    try:
        async for msg in query(prompt=task, options=options):
            if isinstance(msg, SystemMessage) and msg.subtype == "init":
                d = msg.data
                rec["init"] = {k: d.get(k) for k in ("apiKeySource", "model", "permissionMode", "tools", "cwd", "claude_code_version")}
            elif isinstance(msg, AssistantMessage):
                u = msg.usage or {}              # 单次请求的 prompt 长度：Haiku 超过 10 万 token 会涨价
                rec["peak_prompt"] = max(rec.get("peak_prompt", 0), sum(
                    u.get(k) or 0 for k in ("input_tokens", "cache_creation_input_tokens", "cache_read_input_tokens")))
                for b in msg.content:
                    if isinstance(b, ToolUseBlock):
                        call = {"id": b.id, "name": b.name, "input": short(b.input, chars),
                                "t": round(time.monotonic() - t0, 1)}
                        rec["tool_calls"].append(call)
                        pending[b.id] = call
                    elif isinstance(b, TextBlock) and b.text.strip():
                        rec["texts"].append(short(b.text, chars))
            elif isinstance(msg, UserMessage) and isinstance(msg.content, list):
                for b in msg.content:
                    if isinstance(b, ToolResultBlock) and b.tool_use_id in pending:
                        pending[b.tool_use_id]["is_error"] = bool(b.is_error)
                        pending[b.tool_use_id]["result"] = short(result_text(b), chars)
            elif isinstance(msg, ResultMessage):
                rec["result"] = {
                    "subtype": msg.subtype, "is_error": msg.is_error, "num_turns": msg.num_turns,
                    "total_cost_usd": msg.total_cost_usd, "duration_ms": msg.duration_ms,
                    "usage": msg.usage, "final": short(msg.result or "", chars),
                    "permission_denials": getattr(msg, "permission_denials", None),
                }
            save()
    except Exception as e:  # SDK 出错时也要留下记录
        rec["exception"] = f"{type(e).__name__}: {e}"
    save()
    return rec


def main() -> None:
    p = argparse.ArgumentParser()
    p.add_argument("--task-file", required=True)      # 任务有几千字，不放进命令行
    p.add_argument("--model", default=os.environ.get("ANTHROPIC_MODEL_ID", "claude-haiku-5-5"))
    p.add_argument("--max-turns", type=int, default=20)
    p.add_argument("--budget", type=float, default=0.20)
    p.add_argument("--out", default="/out")
    p.add_argument("--record-chars", type=int, default=600, help="每条记录最多留多少字符（泄漏检查要看全文，CI 里调大）")
    a = p.parse_args()
    rec = asyncio.run(run(Path(a.task_file).read_text(encoding="utf-8"), a.model, a.max_turns, a.budget, Path(a.out), a.record_chars))
    r = rec.get("result", {})
    print(json.dumps({"tool_calls": len(rec["tool_calls"]), "subtype": r.get("subtype"),
                      "cost": r.get("total_cost_usd"), "seconds": rec["seconds"],
                      "exception": rec.get("exception")}, ensure_ascii=False))


if __name__ == "__main__":
    main()

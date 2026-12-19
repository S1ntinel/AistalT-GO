#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Offline Yarn Story Graph Generator for Infant God (L1nkO MoD).
Parses all .yarn files under Mods/MyMod/Yarn and exports a compact JSON graph
with all 1,231 node blocks, choices (#line IDs + skill checks), jump/detour edges,
route/character grouping, and precomputed layered DAG layout coordinates.
"""

import argparse
import collections
import glob
import json
import os
import re
import sys

DEFAULT_YARN_DIR = r"E:\steam\steamapps\common\幼神 Demo\Build\Aistalt_Data\StreamingAssets\Mods\MyMod\Yarn"
DEFAULT_OUT_PATH = r"D:\L1nkO_Mod_Dev\mods\L1nkO MoD\Data\story_graph.json"

ROUTE_META = [
    ("main_days", "main_days"),
    ("main_news", "main_news"),
    ("election", "election"),
    ("desert", "desert"),
    ("overseer", "overseer"),
    ("leftwing", "leftwing"),
    ("idol_report", "idol_report"),
    ("minor", "minor"),
]

LINE_ID_RE = re.compile(r"#(line:[0-9a-fA-F]+)")
CHECK_RE = re.compile(r"#Check:([A-Za-z0-9_]+):(\d+)")
JUMP_RE = re.compile(r"<<\s*(jump|detour)\s+([^\s>]+)\s*>>")
ADD_NPC_RE = re.compile(r"<<\s*AddNPC\s+([^\s>]+)")
ADD_CG_RE = re.compile(r"<<\s*AddCG\s+([^\s>]+)")
TAG_STRIP_RE = re.compile(r"\[/?[a-zA-Z0-9_=\"'\s.-]+/?\]")
CMD_STRIP_RE = re.compile(r"<<[^>]*>>")
META_STRIP_RE = re.compile(r"#\S+")
DAY_RE = re.compile(r"(?:Day\s*(\d+)|\$Today\s*==\s*(\d+))", re.IGNORECASE)


def classify_route_and_subgroup(rel_path: str, title: str):
    parts = rel_path.replace("\\", "/").split("/")
    fname = os.path.splitext(parts[-1])[0]
    if parts[0] == "Logic":
        return "main_days", "Logic"
    if parts[0] == "Main" and len(parts) >= 2:
        sec = parts[1]
        if sec == "Days":
            m = re.match(r"(Day\d+)", fname, re.IGNORECASE)
            sub = m.group(1) if m else fname
            return "main_days", sub
        if sec in ("News", "Ends"):
            return "main_news", "Ends" if sec == "Ends" else fname
        if sec == "Function":
            return "main_days", "Function"
        if sec == "Characters" and len(parts) >= 4:
            group = parts[2]
            char_dir = parts[3]
            if char_dir.endswith(".yarn"):
                char_dir = os.path.splitext(char_dir)[0]
            if group == "Election":
                return "election", char_dir
            if group == "Desert":
                return "desert", char_dir
            if group == "Overseer":
                return "overseer", char_dir
            if group == "LeftWing":
                return "leftwing", char_dir
            if group in ("Idol", "Report"):
                return "idol_report", char_dir
            if group == "Minor":
                return "minor", char_dir
            return "minor", char_dir
    return "main_days", fname


def clean_preview_text(raw: str) -> str:
    s = CMD_STRIP_RE.sub("", raw)
    s = META_STRIP_RE.sub("", s)
    s = TAG_STRIP_RE.sub("", s)
    s = re.sub(r"\s+", " ", s).strip()
    if len(s) > 90:
        s = s[:89] + "…"
    return s


def parse_yarn_files(yarn_dir: str):
    files = sorted(glob.glob(os.path.join(yarn_dir, "**", "*.yarn"), recursive=True))
    raw_nodes = []
    title_counts = collections.Counter()

    for fpath in files:
        rel = os.path.relpath(fpath, yarn_dir).replace(os.sep, "/")
        with open(fpath, "r", encoding="utf-8-sig") as fh:
            content = fh.read()
        blocks = re.split(r"^===\s*$", content, flags=re.MULTILINE)
        for b in blocks:
            m = re.search(r"^title:\s*(\S+)", b, flags=re.MULTILINE)
            if not m:
                continue
            title = m.group(1).strip()
            title_counts[title] += 1
            parts = re.split(r"^---\s*$", b, maxsplit=1, flags=re.MULTILINE)
            header = parts[0]
            body = parts[1] if len(parts) > 1 else ""
            raw_nodes.append((rel, title, header, body))

    # Build unique IDs for all 1,231 blocks
    title_seen = collections.Counter()
    nodes = []
    title_to_ids = collections.defaultdict(list)

    for rel, title, header, body in raw_nodes:
        title_seen[title] += 1
        fname = os.path.splitext(os.path.basename(rel))[0]
        if title_counts[title] == 1:
            node_id = title
        else:
            # Disambiguate using Day/file tag + ordinal if still colliding
            base_suffix = fname
            cand = f"{title}#{base_suffix}"
            if any(n["id"] == cand for n in nodes):
                cand = f"{title}#{base_suffix}_{title_seen[title]}"
            node_id = cand

        when_list = [w.strip() for w in re.findall(r"^when:\s*(.+)$", header, flags=re.MULTILINE)]
        when_str = " && ".join(when_list)

        route, sub_group = classify_route_and_subgroup(rel, title)

        # Infer day number
        day = 0
        for probe in (rel, when_str, title):
            dm = DAY_RE.search(probe)
            if dm:
                day = int(dm.group(1) or dm.group(2))
                break

        # Parse body lines (ignoring // comments)
        active_lines = []
        for ln in body.splitlines():
            stripped = ln.lstrip()
            if stripped.startswith("//"):
                continue
            active_lines.append(ln)

        # First dialogue line preview + speaker + AddNPC / AddCG hints
        preview_line_id = ""
        preview_speaker = ""
        preview_fallback = ""
        npc_hint = ""
        cg_hint = ""

        for ln in active_lines:
            st = ln.strip()
            if not npc_hint:
                nm = ADD_NPC_RE.search(st)
                if nm:
                    npc_hint = nm.group(1).strip()
            if not cg_hint:
                cm = ADD_CG_RE.search(st)
                if cm:
                    cg_hint = cm.group(1).strip()
            if not preview_line_id and not st.startswith("<<") and not st.startswith("->"):
                lm = LINE_ID_RE.search(st)
                if lm:
                    preview_line_id = lm.group(1)
                    # Check speaker prefix
                    spk_m = re.match(r"^([A-Za-z0-9_.-]+)\s*:\s*(.*)$", st)
                    if spk_m:
                        preview_speaker = spk_m.group(1)
                        preview_fallback = clean_preview_text(spk_m.group(2))
                    else:
                        preview_fallback = clean_preview_text(st)

        # Parse choices (-> ...) and associate immediate jump/detour targets
        choices = []
        edges = []
        edge_set = set()
        choice_jump_lines = set()

        for i, ln in enumerate(active_lines):
            cm = re.match(r"^(\s*)->\s*(.+)$", ln)
            if cm:
                indent = len(cm.group(1).expandtabs(4))
                ctext = cm.group(2)
                lid_m = LINE_ID_RE.search(ctext)
                chk_m = CHECK_RE.search(ctext)
                c_lid = lid_m.group(1) if lid_m else ""
                c_chk = f"{chk_m.group(1)}:{chk_m.group(2)}" if chk_m else ""
                c_fb = clean_preview_text(ctext)
                c_target = ""
                c_edge_kind = ""
                # Look ahead in indented child lines for first jump/detour
                for j in range(i + 1, len(active_lines)):
                    nxt = active_lines[j]
                    if not nxt.strip():
                        continue
                    n_indent = len(nxt[: len(nxt) - len(nxt.lstrip())].expandtabs(4))
                    if n_indent <= indent:
                        break
                    jm = JUMP_RE.search(nxt)
                    if jm:
                        c_edge_kind = jm.group(1)
                        c_target = jm.group(2)
                        choice_jump_lines.add(j)
                        break
                choice_idx = len(choices)
                choices.append(
                    {
                        "lineId": c_lid,
                        "fallback": c_fb,
                        "target": c_target,
                        "check": c_chk,
                    }
                )
                if c_target:
                    key = (c_target, "choice", choice_idx)
                    if key not in edge_set:
                        edge_set.add(key)
                        edges.append({"to": c_target, "kind": "choice", "choiceIndex": choice_idx})

        # Non-choice jump/detour edges
        for i, ln in enumerate(active_lines):
            if i in choice_jump_lines:
                continue
            for jm in JUMP_RE.finditer(ln):
                ekind = jm.group(1)
                target = jm.group(2)
                key = (target, ekind, -1)
                if key not in edge_set:
                    edge_set.add(key)
                    edges.append({"to": target, "kind": ekind, "choiceIndex": -1})

        # Determine node kind
        tl = title.lower()
        if "ends/" in rel.lower() or tl.startswith("end_") or tl.endswith("_end") or "_end_" in tl:
            kind = "ending"
        elif choices:
            kind = "choice"
        elif tl.startswith("entry_") or tl.startswith("initial") or tl.startswith("welcome") or tl == "tutorial_start":
            kind = "entry"
        elif "hub" in tl:
            kind = "hub"
        elif rel.startswith("Logic/") or rel.startswith("Main/Function/"):
            kind = "logic"
        else:
            kind = "scene"

        # Primary character portrait hint
        char_hint = ""
        if route not in ("main_days", "main_news"):
            char_hint = sub_group
        elif npc_hint:
            char_hint = npc_hint
        elif preview_speaker:
            char_hint = preview_speaker
        else:
            char_hint = "Aistalt"

        node = {
            "id": node_id,
            "yarnTitle": title,
            "route": route,
            "subGroup": sub_group,
            "character": char_hint,
            "cg": cg_hint,
            "day": day,
            "kind": kind,
            "when": when_str,
            "file": rel,
            "previewLineId": preview_line_id,
            "previewSpeaker": preview_speaker,
            "previewFallback": preview_fallback,
            "choices": choices,
            "edges": edges,
            "col": 0,
            "row": 0,
        }
        nodes.append(node)
        title_to_ids[title].append(node_id)

    # Resolve edge `to` targets from yarnTitle -> canonical node id (prefer same file/subGroup/day)
    node_by_id = {n["id"]: n for n in nodes}
    for n in nodes:
        resolved_edges = []
        seen_e = set()
        for e in n["edges"]:
            raw_to = e["to"]
            cands = title_to_ids.get(raw_to, [])
            if not cands:
                target_id = raw_to
            elif len(cands) == 1:
                target_id = cands[0]
            else:
                # Prefer same file, then same subGroup, then same day, else first
                best = cands[0]
                for cid in cands:
                    cn = node_by_id[cid]
                    if cn["file"] == n["file"]:
                        best = cid
                        break
                    if cn["subGroup"] == n["subGroup"] and node_by_id[best]["subGroup"] != n["subGroup"]:
                        best = cid
                    elif n["day"] > 0 and cn["day"] == n["day"] and node_by_id[best]["day"] != n["day"]:
                        best = cid
                target_id = best
            key = (target_id, e["kind"], e["choiceIndex"])
            if key not in seen_e and target_id != n["id"]:
                seen_e.add(key)
                resolved_edges.append({"to": target_id, "kind": e["kind"], "choiceIndex": e["choiceIndex"]})
        n["edges"] = resolved_edges
        for c in n["choices"]:
            raw_t = c["target"]
            if raw_t:
                cands = title_to_ids.get(raw_t, [])
                if len(cands) == 1:
                    c["target"] = cands[0]
                elif len(cands) > 1:
                    best = cands[0]
                    for cid in cands:
                        if node_by_id[cid]["file"] == n["file"]:
                            best = cid
                            break
                    c["target"] = best

    return nodes


def compute_subgroup_layouts(nodes):
    """Assign clean layered (row, col) coordinates per (route, subGroup) for Yuzusoft top-down flow."""
    groups = collections.defaultdict(list)
    for n in nodes:
        groups[(n["route"], n["subGroup"])].append(n)

    for (route, sub), gnodes in groups.items():
        id_set = {n["id"] for n in gnodes}
        nmap = {n["id"]: n for n in gnodes}
        adj = {n["id"]: [] for n in gnodes}
        indeg = {n["id"]: 0 for n in gnodes}

        for n in gnodes:
            for e in n["edges"]:
                to = e["to"]
                if to in id_set and to != n["id"]:
                    adj[n["id"]].append(to)
                    indeg[to] += 1

        # Prioritize Entry / Initial / Day order as roots
        def root_sort_key(n):
            prio = 0 if n["kind"] == "entry" else (1 if n["kind"] == "hub" else 2)
            return (prio, n["day"], indeg[n["id"]], n["file"], n["id"])

        roots = [n["id"] for n in sorted(gnodes, key=root_sort_key) if indeg[n["id"]] == 0]
        if not roots:
            roots = [sorted(gnodes, key=root_sort_key)[0]["id"]]

        # BFS layering (DAG-friendly, ignores back-edges)
        layer = {}
        queue = collections.deque()
        for r in roots:
            layer[r] = 0
            queue.append(r)

        while queue:
            cur = queue.popleft()
            cur_l = layer[cur]
            for nxt in adj[cur]:
                if nxt not in layer:
                    layer[nxt] = cur_l + 1
                    queue.append(nxt)

        # Any disconnected components get appended neatly below
        remaining = [n for n in sorted(gnodes, key=root_sort_key) if n["id"] not in layer]
        while remaining:
            base_row = (max(layer.values()) + 2) if layer else 0
            start = remaining[0]["id"]
            layer[start] = base_row
            q = collections.deque([start])
            while q:
                cur = q.popleft()
                for nxt in adj[cur]:
                    if nxt not in layer:
                        layer[nxt] = layer[cur] + 1
                        q.append(nxt)
            remaining = [n for n in remaining if n["id"] not in layer]

        # Group by row and spread wide rows (max 5 columns per row for readability)
        by_row = collections.defaultdict(list)
        for nid, r in layer.items():
            by_row[r].append(nid)

        final_row = 0
        MAX_COLS = 5
        for orig_r in sorted(by_row.keys()):
            row_ids = sorted(by_row[orig_r], key=lambda x: (nmap[x]["kind"] != "entry", nmap[x]["file"], x))
            for chunk_start in range(0, len(row_ids), MAX_COLS):
                chunk = row_ids[chunk_start : chunk_start + MAX_COLS]
                # Center columns around 0 (shifted to non-negative later)
                for col_i, nid in enumerate(chunk):
                    nmap[nid]["row"] = final_row
                    nmap[nid]["col"] = col_i - (len(chunk) - 1) / 2.0
                final_row += 1


def main():
    parser = argparse.ArgumentParser(description="Generate Infant God Yarn story graph JSON.")
    parser.add_argument("--yarn-dir", default=DEFAULT_YARN_DIR)
    parser.add_argument("--out", default=DEFAULT_OUT_PATH)
    args = parser.parse_args()

    nodes = parse_yarn_files(args.yarn_dir)
    compute_subgroup_layouts(nodes)

    # Summarize routes & subgroups
    route_subgroups = collections.defaultdict(list)
    sub_counts = collections.Counter()
    for n in nodes:
        key = (n["route"], n["subGroup"])
        sub_counts[key] += 1
    for (r, s), cnt in sorted(sub_counts.items(), key=lambda kv: (kv[0][0], -kv[1], kv[0][1])):
        route_subgroups[r].append({"id": s, "count": cnt})

    payload = {
        "version": 1,
        "totalNodes": len(nodes),
        "routes": [
            {
                "id": rid,
                "count": sum(sg["count"] for sg in route_subgroups.get(rid, [])),
                "subGroups": route_subgroups.get(rid, []),
            }
            for rid, _ in ROUTE_META
        ],
        "nodes": nodes,
    }

    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    with open(args.out, "w", encoding="utf-8") as fh:
        json.dump(payload, fh, ensure_ascii=False, separators=(",", ":"))

    size_kb = os.path.getsize(args.out) / 1024.0
    print(f"Generated {args.out}: {len(nodes)} nodes, {size_kb:.1f} KB")
    for r in payload["routes"]:
        print(f"  Route {r['id']:<12}: {r['count']:4d} nodes across {len(r['subGroups'])} sub-groups")


if __name__ == "__main__":
    main()

#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Offline Yarn Story Graph Generator v2.1 for Infant God (L1nkO MoD).

Features:
1. Excludes all non-gameplay Yarn scripts (Logic/, Main/Function/, *VariableDeclare*,
   ForShot, Storage/, Vtuber/, empty day/utility shells) and strips jumps to them.
2. Contracts zero-dialogue/zero-choice pure routing shells inside story files.
3. Merges Yarn Spinner 3 `when:` node-group variants into single logical story nodes.
4. Organizes routes around Main Story + Core/Major Characters + Minor Characters.
5. Produces ultra-clean, top-down converging, near-zero-crossing layouts:
   - Visual transitive reduction (eliminates redundant skip-shortcuts while keeping choice links)
   - Parallel convergence bundle super-nodes (P -> {S1..Sk} -> C) rendered as compact brackets
   - Side-attached detour leaf bus clusters (P -> {L1..Lm}) hanging neatly to the right
   - Sugiyama longest-path layering + barycenter + pairwise swap crossing reduction
   - Vertical Constraint Graph (VCG) channel routing for zero-crossing orthogonal buses
   - Built-in geometry & crossing verifier.
"""

import argparse
import collections
import glob
import json
import os
import re

DEFAULT_YARN_DIR = r"E:\steam\steamapps\common\幼神 Demo\Build\Aistalt_Data\StreamingAssets\Mods\MyMod\Yarn"
DEFAULT_OUT_PATH = r"D:\L1nkO_Mod_Dev\mods\L1nkO MoD\Data\story_graph.json"

# Card geometry (graph-space pixels, shared with StoryTreeWindow.cs)
FLOW_W = 236.0
FLOW_H = 60.0
LEAF_W = 212.0
LEAF_H = 42.0
BUNDLE_ITEM_W = 218.0
BUNDLE_ITEM_H = 44.0
BUNDLE_GAP_X = 22.0
BUNDLE_GAP_Y = 10.0
BUNDLE_PAD_TOP = 20.0
BUNDLE_PAD_BOT = 20.0

FLOW_GAP_X = 56.0
FLOW_GAP_Y = 66.0
LEAF_GAP_X = 28.0
LEAF_GAP_Y = 10.0
SIDE_BUS_OFFSET = 20.0
SIDE_CLUSTER_GAP = 44.0
COMP_GAP_Y = 88.0
GRAPH_PAD_X = 115.0
GRAPH_PAD_Y = 60.0

ROUTE_DEFS = [
    ("main_story", "main", "Aistalt"),
    ("char_aistalt", "main", "Aistalt"),
    ("char_greta", "main", "Greta"),
    ("char_maogirl", "main", "MaoGirl"),
    ("char_overseer", "main", "Nerd"),
    ("char_major", "major", "Soldier"),
    ("char_minor", "minor", "BotChecker"),
]

SUBGROUP_ORDER = {
    "main_story": ["Main_Day1", "Main_Days", "Main_NewsEnds"],
    "char_aistalt": ["Aistalt_Day", "Aistalt_Night"],
    "char_greta": [
        "Greta_Act1",
        "Greta_Act2",
        "Greta_Act3_Core",
        "Greta_Act3_Debate1",
        "Greta_Act3_Debate2",
        "Greta_Proof",
    ],
    "char_maogirl": ["MaoGirl_Act1", "MaoGirl_Act2"],
    "char_overseer": [
        "Company",
        "Nerd_1",
        "Nerd_2",
        "Cop_1",
        "Cop_2",
        "MoldLand_1",
        "MoldLand_2",
        "Hachimide",
        "Nana",
    ],
    "char_major": [
        "Soldier",
        "Masturbator",
        "Gachi",
        "Journalist",
        "Victim",
        "Terrorist",
        "Muslim",
        "Judge",
        "NoBody",
        "Vmz",
    ],
    "char_minor": [
        "BotChecker_1",
        "BotChecker_2",
        "Greenguard",
        "Gothic",
        "Veteran",
        "Worker",
        "Docker",
        "Trump",
        "Biden",
        "Commissar",
        "Mesuga",
        "Boss",
        "Seer",
        "Censored",
    ],
}

EXCLUDED_TITLES = {
    "Plan_Record_D14",
    "Initial_Node",
    "Dream_Node",
    "Aistalt_NightConnectNPC",
    "Greta_ForceTalk_Check",
    "Greta_3_DamageOrLose",
    "Greta_3_ActualDamage",
    "Night_Report_TechCheck",
}

LINE_ID_RE = re.compile(r"#(line:[0-9a-fA-F]+)")
CHECK_RE = re.compile(r"#Check:([A-Za-z0-9_]+):(\d+)")
JUMP_RE = re.compile(r"<<\s*(jump|detour)\s+([^\s>]+)\s*>>")
ADD_NPC_RE = re.compile(r"<<\s*AddNPC\s+([^\s>]+)")
ADD_CG_RE = re.compile(r"<<\s*AddCG\s+([^\s>]+)")
TAG_STRIP_RE = re.compile(r"\[/?[a-zA-Z0-9_=\"'\s.-]+/?\]")
CMD_STRIP_RE = re.compile(r"<<.*?>>")
META_STRIP_RE = re.compile(r"#\S+")
DAY_RE = re.compile(r"(?:Day\s*(\d+)|\$Today\s*==\s*(\d+))", re.IGNORECASE)


def is_excluded_file(rel: str) -> bool:
    rl = rel.lower()
    if rl.startswith("logic/") or rl.startswith("main/function/"):
        return True
    if "variabledeclare" in rl or rl == "main/days/forshot.yarn":
        return True
    if "/vtuber/" in rl:
        return True
    return False


def classify_character_route(rel: str, title: str):
    parts = rel.replace("\\", "/").split("/")
    fname = os.path.splitext(parts[-1])[0]

    if parts[0] == "Main" and len(parts) >= 2:
        sec = parts[1]
        if sec == "Days":
            return ("main_story", "Main_Day1" if fname.lower().startswith("day1") else "Main_Days", "Aistalt")
        if sec in ("News", "Ends"):
            return ("main_story", "Main_NewsEnds", "Aistalt")
        if sec == "Characters" and len(parts) >= 4:
            char = parts[3]
            sub = parts[4] if len(parts) >= 5 and not parts[4].endswith(".yarn") else fname

            if char == "Aistalt":
                if "cg_theassault" in fname.lower():
                    return ("char_minor", "Censored", "Censored")
                is_night = sub == "Night" or "night" in fname.lower() or "investigate" in fname.lower()
                return ("char_aistalt", "Aistalt_Night" if is_night else "Aistalt_Day", "Aistalt")

            if char == "Storage":
                if "seer" in rel.lower():
                    return ("char_minor", "Seer", "Seer")
                return ("char_minor", fname, fname)

            if char == "Greta":
                if sub == "Greta_1":
                    return ("char_greta", "Greta_Act1", "Greta")
                if sub == "Greta_2":
                    return ("char_greta", "Greta_Act2", "Greta")
                if "proof" in fname.lower() or "proof" in title.lower():
                    return ("char_greta", "Greta_Proof", "Greta")
                if fname in ("Greta_3_WhatsAnger", "Greta_3_WhatsEnviron"):
                    return ("char_greta", "Greta_Act3_Debate1", "Greta")
                if fname in ("Greta_3_WhatsFunny", "Greta_3_WhatsMoral"):
                    return ("char_greta", "Greta_Act3_Debate2", "Greta")
                return ("char_greta", "Greta_Act3_Core", "Greta")

            if char == "MaoGirl":
                if "worker" in fname.lower():
                    return ("char_minor", "Worker", "Worker")
                if "labour" in fname.lower() or "docker" in fname.lower():
                    return ("char_minor", "Docker", "Docker")
                is_act2 = sub == "MaoGirl_2" or "maogirl_2" in fname.lower()
                return ("char_maogirl", "MaoGirl_Act2" if is_act2 else "MaoGirl_Act1", "MaoGirl")

            if char == "Company":
                return ("char_overseer", "Company", "Company")
            if char == "Nerd":
                return ("char_overseer", "Nerd_2" if sub == "Nerd_2" else "Nerd_1", "Nerd")
            if char == "Cop":
                is_act2 = sub == "Cop_ReportSelf" or "cop_2" in fname.lower() or "reportself" in fname.lower()
                return ("char_overseer", "Cop_2" if is_act2 else "Cop_1", "Cop")
            if char == "MoldLand":
                return ("char_overseer", "MoldLand_2" if sub == "MoldLand_2" else "MoldLand_1", "MoldLand")
            if char in ("Hachimide", "Nana"):
                return ("char_overseer", char, char)

            if char in ("Soldier", "Masturbator", "Gachi", "Journalist", "Victim", "Terrorist", "Muslim", "Judge", "NoBody", "Vmz"):
                return ("char_major", char, char)

            if char == "BotChecker":
                is_act2 = "botchecker_2" in fname.lower() or "botchecker_3" in fname.lower()
                return ("char_minor", "BotChecker_2" if is_act2 else "BotChecker_1", "BotChecker")
            return ("char_minor", char, char)

    return ("main_story", "Main_Days", "Aistalt")


def clean_preview_text(raw: str) -> str:
    s = re.sub(r"^\s*(?:=>|->)\s*", "", raw)
    s = re.sub(r"//.*$", "", s)
    s = CMD_STRIP_RE.sub("", s)
    s = META_STRIP_RE.sub("", s)
    s = TAG_STRIP_RE.sub("", s)
    s = re.sub(r"\s+", " ", s).strip()
    if len(s) > 90:
        s = s[:89] + "…"
    return s


def make_clean_label(title: str, char_name: str) -> str:
    s = re.sub(r"#.*$", "", title)
    prefixes = [
        f"Entry_{char_name}_",
        f"Entry_{char_name}",
        f"{char_name}_1_",
        f"{char_name}_2_",
        f"{char_name}_3_",
        f"{char_name}_",
    ]
    for p in prefixes:
        if s.lower().startswith(p.lower()) and len(s) > len(p) + 1:
            s = s[len(p) :]
            break
    s = s.replace("_", " ").strip()
    return s if s else title


def parse_and_clean_yarn(yarn_dir: str):
    files = sorted(glob.glob(os.path.join(yarn_dir, "**", "*.yarn"), recursive=True))

    raw_blocks = []
    for fpath in files:
        rel = os.path.relpath(fpath, yarn_dir).replace(os.sep, "/")
        if is_excluded_file(rel):
            continue
        with open(fpath, "r", encoding="utf-8-sig") as fh:
            content = fh.read()
        blocks = re.split(r"^===\s*$", content, flags=re.MULTILINE)
        for idx, b in enumerate(blocks):
            m = re.search(r"^title:\s*(\S+)", b, flags=re.MULTILINE)
            if not m:
                continue
            title = m.group(1).strip()
            if title in EXCLUDED_TITLES:
                continue
            parts = re.split(r"^---\s*$", b, maxsplit=1, flags=re.MULTILINE)
            header = parts[0]
            body = parts[1] if len(parts) > 1 else ""
            raw_blocks.append((rel, idx, title, header, body))

    merged_map = collections.OrderedDict()
    title_to_ids = collections.defaultdict(list)

    for rel, order_idx, title, header, body in raw_blocks:
        fname = os.path.splitext(os.path.basename(rel))[0]
        if rel.startswith("Main/Days/") and title in ("Welcome_Node", "Live_Node", "Live_Hub", "Chat_Node"):
            node_id = f"{title}#{fname}"
        elif rel.startswith("Main/News/") and title == "News":
            node_id = f"{title}#{fname}"
        else:
            node_id = title

        when_list = [w.strip() for w in re.findall(r"^when:\s*(.+)$", header, flags=re.MULTILINE)]
        when_str = " && ".join(when_list)
        route, sub_group, char_tech = classify_character_route(rel, title)

        day = 0
        for probe in (rel, when_str, title):
            dm = DAY_RE.search(probe)
            if dm:
                day = int(dm.group(1) or dm.group(2))
                break

        active_lines = [ln for ln in body.splitlines() if ln.lstrip() and not ln.lstrip().startswith("//")]

        dlg_count = 0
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
            if not st.startswith("<<") and not st.startswith("->"):
                lm = LINE_ID_RE.search(st)
                if lm:
                    dlg_count += 1
                    if not preview_line_id:
                        preview_line_id = lm.group(1)
                        st_no_arrow = re.sub(r"^=>\s*", "", st)
                        spk_m = re.match(r"^([A-Za-z0-9_.-]+)\s*:\s*(.*)$", st_no_arrow)
                        if spk_m:
                            preview_speaker = spk_m.group(1)
                            preview_fallback = clean_preview_text(spk_m.group(2))
                        else:
                            preview_fallback = clean_preview_text(st_no_arrow)

        choices = []
        edges = []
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
                for j in range(i + 1, len(active_lines)):
                    nxt = active_lines[j]
                    if not nxt.strip():
                        continue
                    n_indent = len(nxt[: len(nxt) - len(nxt.lstrip())].expandtabs(4))
                    if n_indent <= indent:
                        break
                    jm = JUMP_RE.search(nxt)
                    if jm:
                        c_target = jm.group(2)
                        choice_jump_lines.add(j)
                        break
                choices.append({"lineId": c_lid, "fallback": c_fb, "target": c_target, "check": c_chk})
                if c_target:
                    edges.append({"to": c_target, "kind": "choice", "choiceIndex": len(choices) - 1})

        for i, ln in enumerate(active_lines):
            if i in choice_jump_lines:
                continue
            for jm in JUMP_RE.finditer(ln):
                edges.append({"to": jm.group(2), "kind": jm.group(1), "choiceIndex": -1})

        if node_id not in merged_map:
            merged_map[node_id] = {
                "id": node_id,
                "yarnTitle": title,
                "route": route,
                "subGroup": sub_group,
                "character": char_tech if char_tech else (npc_hint or preview_speaker or "Aistalt"),
                "cg": cg_hint,
                "day": day,
                "kind": "scene",
                "when": when_str,
                "file": rel,
                "cleanLabel": make_clean_label(title, char_tech),
                "previewLineId": preview_line_id,
                "previewSpeaker": preview_speaker,
                "previewFallback": preview_fallback,
                "variants": 1,
                "dlgCount": dlg_count,
                "choices": list(choices),
                "rawEdges": list(edges),
                "order": len(merged_map),
            }
            title_to_ids[title].append(node_id)
        else:
            existing = merged_map[node_id]
            existing["variants"] += 1
            existing["dlgCount"] += dlg_count
            if not existing["previewLineId"] and preview_line_id:
                existing["previewLineId"] = preview_line_id
                existing["previewSpeaker"] = preview_speaker
                existing["previewFallback"] = preview_fallback
            if not existing["cg"] and cg_hint:
                existing["cg"] = cg_hint
            if existing["day"] == 0 and day > 0:
                existing["day"] = day
            seen_ch = {(c["lineId"] or c["fallback"], c["target"]) for c in existing["choices"]}
            for c in choices:
                ck = (c["lineId"] or c["fallback"], c["target"])
                if ck not in seen_ch:
                    seen_ch.add(ck)
                    existing["choices"].append(c)
            existing["rawEdges"].extend(edges)

    for n in merged_map.values():
        resolved = []
        seen = set()
        for e in n["rawEdges"]:
            cands = title_to_ids.get(e["to"], [])
            if not cands:
                continue
            target_id = cands[0]
            if len(cands) > 1:
                for cid in cands:
                    cn = merged_map[cid]
                    if cn["file"] == n["file"] or cn["subGroup"] == n["subGroup"]:
                        target_id = cid
                        break
            if target_id == n["id"]:
                continue
            key = (target_id, e["kind"])
            if key not in seen:
                seen.add(key)
                resolved.append({"to": target_id, "kind": e["kind"], "choiceIndex": e["choiceIndex"]})
        n["edges"] = resolved
        for c in n["choices"]:
            if not c["target"]:
                continue
            cands = title_to_ids.get(c["target"], [])
            if not cands:
                c["target"] = ""
            else:
                best = cands[0]
                for cid in cands:
                    if merged_map[cid]["file"] == n["file"] or merged_map[cid]["subGroup"] == n["subGroup"]:
                        best = cid
                        break
                c["target"] = best

    shells = {nid for nid, n in merged_map.items() if n["dlgCount"] == 0 and len(n["choices"]) == 0}

    def expand_through_shells(start_id: str, visited=None):
        if visited is None:
            visited = set()
        if start_id in visited or start_id not in merged_map:
            return []
        visited.add(start_id)
        if start_id not in shells:
            return [start_id]
        out = []
        for e in merged_map[start_id]["edges"]:
            out.extend(expand_through_shells(e["to"], visited))
        return out

    playable = collections.OrderedDict()
    for nid, n in merged_map.items():
        if nid in shells:
            continue
        bridged_edges = []
        seen_to = set()
        for e in n["edges"]:
            for real_to in expand_through_shells(e["to"]):
                if real_to == nid or real_to in shells or real_to in seen_to:
                    continue
                seen_to.add(real_to)
                bridged_edges.append({"to": real_to, "kind": e["kind"], "choiceIndex": e["choiceIndex"]})
        n["edges"] = bridged_edges

        for c in n["choices"]:
            if c["target"]:
                targets = [t for t in expand_through_shells(c["target"]) if t != nid and t not in shells]
                c["target"] = targets[0] if targets else ""

        tl = n["yarnTitle"].lower()
        rel_l = n["file"].lower()
        if "ends/" in rel_l or tl.startswith("end_") or tl.endswith("_end") or "_end_" in tl:
            n["kind"] = "ending"
        elif tl.startswith("entry_") or tl.startswith("welcome") or tl == "tutorial_start" or "pretalk_entry" in tl or tl.endswith("entrance"):
            n["kind"] = "entry"
        elif len(n["choices"]) >= 4 or "hub" in tl or "weask" in tl or "attack_round" in tl:
            n["kind"] = "hub"
        elif len(n["choices"]) > 0:
            n["kind"] = "choice"
        else:
            n["kind"] = "scene"

        del n["rawEdges"]
        del n["dlgCount"]
        playable[nid] = n

    return list(playable.values())


def transitive_reduction(adj, node_ids):
    """Remove redundant transitive edges u -> v when an indirect path u -> w -> ... -> v exists."""
    # Compute reachability in DAG
    reach = {}
    for u in node_ids:
        seen = set()
        stack = list(adj[u])
        while stack:
            cur = stack.pop()
            if cur in seen:
                continue
            seen.add(cur)
            stack.extend(adj[cur])
        reach[u] = seen

    reduced = {u: [] for u in node_ids}
    for u in node_ids:
        for v in adj[u]:
            is_redundant = any((v in reach[w]) for w in adj[u] if w != v)
            if not is_redundant:
                reduced[u].append(v)
    return reduced


def solve_channel_tracks(edges_geom):
    """
    Assign non-crossing horizontal bus track indices using Vertical Constraint Graph (VCG)
    plus greedy interval packing.
    edges_geom: list of dicts {key, sx, ex}
    Returns (track_by_key, num_tracks).
    """
    if not edges_geom:
        return {}, 0

    keys = [e["key"] for e in edges_geom]
    info = {e["key"]: e for e in edges_geom}
    span = {e["key"]: (min(e["sx"], e["ex"]), max(e["sx"], e["ex"])) for e in edges_geom}

    # Build VCG: a -> b means track[a] < track[b] (a routed ABOVE b)
    vcg = {k: set() for k in keys}
    for a in keys:
        ea = info[a]
        xa1, xa2 = span[a]
        for b in keys:
            if a == b:
                continue
            eb = info[b]
            xb1, xb2 = span[b]
            # If a's source vertical stem sx_a is strictly inside b's horizontal span, a MUST be above b
            if xb1 + 1.0 < ea["sx"] < xb2 - 1.0:
                vcg[a].add(b)
            # If a's target vertical drop ex_a is strictly inside b's horizontal span, b MUST be above a
            if xb1 + 1.0 < ea["ex"] < xb2 - 1.0:
                vcg[b].add(a)

    # Break any 2-cycles or rare cycles greedily by keeping shorter-span constraints
    indeg = {k: 0 for k in keys}
    for u in keys:
        for v in list(vcg[u]):
            if u in vcg[v]:
                # Mutual constraint: break deterministically
                if u > v:
                    vcg[u].remove(v)
    for u in keys:
        for v in vcg[u]:
            indeg[v] += 1

    # Assign level via topological longest path + interval packing among same-level non-overlapping spans
    level = {k: 0 for k in keys}
    q = collections.deque(sorted([k for k in keys if indeg[k] == 0], key=lambda k: (span[k][0], span[k][1])))
    visited = set()
    while q:
        u = q.popleft()
        visited.add(u)
        for v in vcg[u]:
            if level[v] < level[u] + 1:
                level[v] = level[u] + 1
            indeg[v] -= 1
            if indeg[v] == 0:
                q.append(v)
    for k in keys:
        if k not in visited:
            level[k] = max(level.values(), default=0) + 1

    # Within each VCG level, pack non-overlapping horizontal intervals onto the same track
    by_lvl = collections.defaultdict(list)
    for k in keys:
        by_lvl[level[k]].append(k)

    assigned = {}
    next_track = 0
    for lvl in sorted(by_lvl.keys()):
        items = sorted(by_lvl[lvl], key=lambda k: (span[k][0], span[k][1]))
        lvl_ends = []
        for k in items:
            x1, x2 = span[k]
            placed = -1
            for ti, end_x in enumerate(lvl_ends):
                if x1 >= end_x + 12.0:
                    placed = ti
                    lvl_ends[ti] = x2
                    break
            if placed < 0:
                placed = len(lvl_ends)
                lvl_ends.append(x2)
            assigned[k] = next_track + placed
        next_track += max(1, len(lvl_ends))

    return assigned, next_track


def layout_and_route_subgroup(gnodes):
    """
    Compute compact, converging, zero/near-zero-crossing top-down layout & orthogonal edge routing.
    """
    id_set = {n["id"] for n in gnodes}
    nmap = {n["id"]: n for n in gnodes}

    raw_adj = {n["id"]: [] for n in gnodes}
    raw_indeg = {n["id"]: 0 for n in gnodes}
    for n in gnodes:
        for e in n["edges"]:
            to = e["to"]
            if to in id_set and to != n["id"] and to not in raw_adj[n["id"]]:
                raw_adj[n["id"]].append(to)
                raw_indeg[to] += 1

    def node_start_priority(nid):
        n = nmap[nid]
        k_prio = 0 if n["kind"] == "entry" else (1 if n["kind"] == "hub" else (3 if n["kind"] == "ending" else 2))
        return (k_prio, raw_indeg[nid], n["day"], n["order"])

    # 1. Break cycles strictly via DFS from natural roots
    roots_order = sorted(id_set, key=node_start_priority)
    dfs_state = {}
    dag_adj = {nid: [] for nid in id_set}

    def dfs_acyclic(u):
        dfs_state[u] = 1
        for v in raw_adj[u]:
            st = dfs_state.get(v, 0)
            if st == 1:
                continue
            dag_adj[u].append(v)
            if st == 0:
                dfs_acyclic(v)
        dfs_state[u] = 2

    for r in roots_order:
        if dfs_state.get(r, 0) == 0:
            dfs_acyclic(r)

    # 2. Transitive reduction: eliminate redundant shortcut skip-edges for clean top-down convergence
    dag_adj = transitive_reduction(dag_adj, id_set)
    dag_parents = {nid: [] for nid in id_set}
    for u, vs in dag_adj.items():
        for v in vs:
            dag_parents[v].append(u)

    # 3. Partition undirected connected components
    undir = {nid: set() for nid in id_set}
    for u, vs in dag_adj.items():
        for v in vs:
            undir[u].add(v)
            undir[v].add(u)

    visited_cc = set()
    components = []
    for r in roots_order:
        if r in visited_cc:
            continue
        comp = []
        q = collections.deque([r])
        visited_cc.add(r)
        while q:
            cur = q.popleft()
            comp.append(cur)
            for nb in undir[cur]:
                if nb not in visited_cc:
                    visited_cc.add(nb)
                    q.append(nb)
        components.append(comp)

    components.sort(key=lambda c: (0 if any(nmap[x]["kind"] == "entry" for x in c) else 1, -len(c), min(nmap[x]["order"] for x in c)))

    all_routed_edges = []
    all_node_rects = {}
    cursor_y = GRAPH_PAD_Y
    global_min_x = float("inf")
    global_max_x = float("-inf")

    for comp in components:
        # Step A: Identify side-attached detour leaves (0-out, 1-in, non-ending)
        side_leaves_by_parent = collections.defaultdict(list)
        side_leaf_set = set()
        for u in comp:
            pure_leaves = [
                v
                for v in dag_adj[u]
                if len(dag_adj[v]) == 0 and len(dag_parents[v]) == 1 and nmap[v]["kind"] != "ending"
            ]
            non_leaves = [v for v in dag_adj[u] if v not in pure_leaves]
            if len(pure_leaves) >= 3 or (len(pure_leaves) >= 1 and len(non_leaves) >= 1):
                pure_leaves.sort(key=lambda x: nmap[x]["order"])
                side_leaves_by_parent[u] = pure_leaves
                side_leaf_set.update(pure_leaves)

        # Step B: Identify Parallel Convergence Bundles:
        # Multiple siblings S1..Sk (k >= 2) that all share the EXACT same single parent P and single child C
        # and have no side leaves of their own.
        bundle_groups = collections.defaultdict(list)
        for u in comp:
            if u in side_leaf_set or u in side_leaves_by_parent:
                continue
            if len(dag_parents[u]) == 1 and len(dag_adj[u]) == 1:
                p = dag_parents[u][0]
                c = dag_adj[u][0]
                if p not in side_leaf_set and c not in side_leaf_set:
                    bundle_groups[(p, c)].append(u)

        bundles = {}  # bundle_id -> {parent, child, members, w, h, cols}
        bundled_member_set = set()
        for (p, c), members in bundle_groups.items():
            if len(members) >= 2:
                members.sort(key=lambda x: nmap[x]["order"])
                bid = f"__BUNDLE__{p}__{c}"
                cols = 2 if len(members) > 5 else 1
                rows_per_col = (len(members) + cols - 1) // cols
                bw = cols * BUNDLE_ITEM_W + (cols - 1) * BUNDLE_GAP_X + 24.0
                bh = BUNDLE_PAD_TOP + rows_per_col * BUNDLE_ITEM_H + max(0, rows_per_col - 1) * BUNDLE_GAP_Y + BUNDLE_PAD_BOT
                bundles[bid] = {
                    "id": bid,
                    "parent": p,
                    "child": c,
                    "members": members,
                    "cols": cols,
                    "rows": rows_per_col,
                    "w": bw,
                    "h": bh,
                    "order": nmap[members[0]]["order"],
                }
                bundled_member_set.update(members)

        # Build contracted macro-graph (macro_nodes = flow_nodes + bundle super-nodes)
        base_flow = [u for u in comp if u not in side_leaf_set and u not in bundled_member_set]
        if not base_flow:
            base_flow = list(comp)
            side_leaves_by_parent.clear()
            side_leaf_set.clear()
            bundles.clear()
            bundled_member_set.clear()

        macro_nodes = list(base_flow) + list(bundles.keys())
        macro_set = set(macro_nodes)
        m_adj = {u: [] for u in macro_nodes}
        m_par = {u: [] for u in macro_nodes}

        for u in base_flow:
            for v in dag_adj[u]:
                if v in macro_set and v not in m_adj[u]:
                    m_adj[u].append(v)
                    m_par[v].append(u)
        for bid, binfo in bundles.items():
            p, c = binfo["parent"], binfo["child"]
            if p in macro_set and c in macro_set:
                if bid not in m_adj[p]:
                    m_adj[p].append(bid)
                    m_par[bid].append(p)
                if c not in m_adj[bid]:
                    m_adj[bid].append(c)
                    m_par[c].append(bid)

        def macro_order(mid):
            return bundles[mid]["order"] if mid in bundles else nmap[mid]["order"]

        def macro_size(mid):
            if mid in bundles:
                return bundles[mid]["w"], bundles[mid]["h"]
            return FLOW_W, FLOW_H

        def cluster_dims(mid):
            leaves = side_leaves_by_parent.get(mid, [])
            if not leaves:
                return 0.0, 0.0, 0
            cols = 2 if len(leaves) > 6 else 1
            rows_per_col = (len(leaves) + cols - 1) // cols
            cw = SIDE_CLUSTER_GAP + cols * LEAF_W + (cols - 1) * LEAF_GAP_X
            ch = rows_per_col * LEAF_H + max(0, rows_per_col - 1) * LEAF_GAP_Y
            return cw, ch, cols

        # Topological sort + longest-path layering on macro-graph
        indeg_m = {u: len(m_par[u]) for u in macro_nodes}
        ready = sorted([u for u in macro_nodes if indeg_m[u] == 0], key=macro_order)
        topo = []
        q = collections.deque(ready)
        while q:
            u = q.popleft()
            topo.append(u)
            for v in m_adj[u]:
                indeg_m[v] -= 1
                if indeg_m[v] == 0:
                    q.append(v)
        for u in macro_nodes:
            if u not in topo:
                topo.append(u)

        layer = {u: 0 for u in macro_nodes}
        for u in topo:
            for v in m_adj[u]:
                if layer[v] < layer[u] + 1:
                    layer[v] = layer[u] + 1

        # Push rootless sources down close to children to shorten spans
        for u in reversed(topo):
            if m_adj[u] and not m_par[u]:
                min_c = min(layer[v] for v in m_adj[u])
                if min_c - 1 > layer[u]:
                    layer[u] = min_c - 1

        used_l = sorted(set(layer.values()))
        l_remap = {old: idx for idx, old in enumerate(used_l)}
        for u in macro_nodes:
            layer[u] = l_remap[layer[u]]

        layers_dict = collections.defaultdict(list)
        for u in macro_nodes:
            layers_dict[layer[u]].append(u)
        max_l = max(layers_dict.keys())

        for l_idx in range(max_l + 1):
            layers_dict[l_idx].sort(key=macro_order)

        # Crossing reduction (barycenter + full adjacent swap passes)
        def count_pair_crossings(upper, lower):
            pu = {u: i for i, u in enumerate(upper)}
            pl = {v: i for i, v in enumerate(lower)}
            el = [(pu[u], pl[v]) for u in upper for v in m_adj[u] if v in pl]
            c = 0
            for i in range(len(el)):
                a1, b1 = el[i]
                for j in range(i + 1, len(el)):
                    a2, b2 = el[j]
                    if (a1 < a2 and b1 > b2) or (a1 > a2 and b1 < b2):
                        c += 1
            return c

        for _ in range(10):
            for l_idx in range(1, max_l + 1):
                prev_pos = {u: i for i, u in enumerate(layers_dict[l_idx - 1])}
                layers_dict[l_idx].sort(
                    key=lambda v: (
                        sum(prev_pos[p] for p in m_par[v] if p in prev_pos) / max(1, sum(1 for p in m_par[v] if p in prev_pos))
                        if any(p in prev_pos for p in m_par[v])
                        else 1e6 + macro_order(v)
                    )
                )
                row = layers_dict[l_idx]
                improved = True
                while improved:
                    improved = False
                    for i in range(len(row) - 1):
                        b_c = count_pair_crossings(layers_dict[l_idx - 1], row)
                        row[i], row[i + 1] = row[i + 1], row[i]
                        a_c = count_pair_crossings(layers_dict[l_idx - 1], row)
                        if a_c < b_c:
                            improved = True
                        else:
                            row[i], row[i + 1] = row[i + 1], row[i]
            for l_idx in range(max_l - 1, -1, -1):
                next_pos = {v: i for i, v in enumerate(layers_dict[l_idx + 1])}
                layers_dict[l_idx].sort(
                    key=lambda u: (
                        sum(next_pos[c] for c in m_adj[u] if c in next_pos) / max(1, sum(1 for c in m_adj[u] if c in next_pos))
                        if any(c in next_pos for c in m_adj[u])
                        else 1e6 + macro_order(u)
                    )
                )
                row = layers_dict[l_idx]
                improved = True
                while improved:
                    improved = False
                    for i in range(len(row) - 1):
                        b_c = count_pair_crossings(row, layers_dict[l_idx + 1])
                        row[i], row[i + 1] = row[i + 1], row[i]
                        a_c = count_pair_crossings(row, layers_dict[l_idx + 1])
                        if a_c < b_c:
                            improved = True
                        else:
                            row[i], row[i + 1] = row[i + 1], row[i]

        # Assign X coordinates per layer (centered symmetrically, keeping single-node spine aligned at x=0)
        macro_rect = {}  # mid -> (x, y, w, h)
        mx_pos = {}
        for l_idx in range(max_l + 1):
            row = layers_dict[l_idx]
            if len(row) == 1:
                mw, _ = macro_size(row[0])
                mx_pos[row[0]] = -mw * 0.5
            else:
                slots = []
                for u in row:
                    mw, _ = macro_size(u)
                    cw, _, _ = cluster_dims(u)
                    slots.append((u, mw + cw))
                tot_w = sum(sw for _, sw in slots) + max(0, len(row) - 1) * FLOW_GAP_X
                cur_x = -tot_w * 0.5
                for u, sw in slots:
                    mx_pos[u] = cur_x
                    cur_x += sw + FLOW_GAP_X

        # Assign Y coordinates per layer and unpack bundles + side leaves into real node rects
        cur_y = cursor_y
        layer_top_y = {}
        layer_bot_y = {}
        for l_idx in range(max_l + 1):
            row = layers_dict[l_idx]
            layer_top_y[l_idx] = cur_y
            max_h = FLOW_H
            for u in row:
                mw, mh = macro_size(u)
                ux = mx_pos[u]
                uy = cur_y
                macro_rect[u] = (ux, uy, mw, mh)
                max_h = max(max_h, mh)

                if u in bundles:
                    binfo = bundles[u]
                    cols = binfo["cols"]
                    r_per_c = binfo["rows"]
                    for idx_m, mem in enumerate(binfo["members"]):
                        bc = idx_m // r_per_c
                        br = idx_m % r_per_c
                        bx = ux + 12.0 + bc * (BUNDLE_ITEM_W + BUNDLE_GAP_X)
                        by = uy + BUNDLE_PAD_TOP + br * (BUNDLE_ITEM_H + BUNDLE_GAP_Y)
                        all_node_rects[mem] = (bx, by, BUNDLE_ITEM_W, BUNDLE_ITEM_H)
                        nmap[mem]["x"] = round(bx, 1)
                        nmap[mem]["y"] = round(by, 1)
                        nmap[mem]["w"] = BUNDLE_ITEM_W
                        nmap[mem]["h"] = BUNDLE_ITEM_H
                        nmap[mem]["isSideLeaf"] = True
                        nmap[mem]["parentId"] = binfo["parent"]
                        nmap[mem]["row"] = l_idx
                else:
                    all_node_rects[u] = (ux, uy, FLOW_W, FLOW_H)
                    nmap[u]["x"] = round(ux, 1)
                    nmap[u]["y"] = round(uy, 1)
                    nmap[u]["w"] = FLOW_W
                    nmap[u]["h"] = FLOW_H
                    nmap[u]["isSideLeaf"] = False
                    nmap[u]["row"] = l_idx

                    leaves = side_leaves_by_parent.get(u, [])
                    if leaves:
                        cw, ch, cols = cluster_dims(u)
                        r_per_c = (len(leaves) + cols - 1) // cols
                        base_lx = ux + FLOW_W + SIDE_CLUSTER_GAP
                        base_ly = cur_y + 4.0
                        for idx_l, lv in enumerate(leaves):
                            lc = idx_l // r_per_c
                            lr = idx_l % r_per_c
                            lx = base_lx + lc * (LEAF_W + LEAF_GAP_X)
                            ly = base_ly + lr * (LEAF_H + LEAF_GAP_Y)
                            all_node_rects[lv] = (lx, ly, LEAF_W, LEAF_H)
                            nmap[lv]["x"] = round(lx, 1)
                            nmap[lv]["y"] = round(ly, 1)
                            nmap[lv]["w"] = LEAF_W
                            nmap[lv]["h"] = LEAF_H
                            nmap[lv]["isSideLeaf"] = True
                            nmap[lv]["parentId"] = u
                            nmap[lv]["row"] = l_idx
                        max_h = max(max_h, 4.0 + ch)

            layer_bot_y[l_idx] = cur_y + max_h
            next_edges_cnt = sum(1 for u in row for v in m_adj[u] if layer[v] == l_idx + 1)
            extra_gap = min(48.0, max(0, next_edges_cnt - 2) * 8.0)
            cur_y = layer_bot_y[l_idx] + FLOW_GAP_Y + extra_gap

        comp_min_x = min(all_node_rects[n][0] for n in comp)
        comp_max_x = max(all_node_rects[n][0] + all_node_rects[n][2] for n in comp)

        # Route 1: Side-attached detour leaves (zero-crossing right-side tree bus)
        for u, leaves in side_leaves_by_parent.items():
            px, py, pw, ph = all_node_rects[u]
            p_cy = py + ph * 0.5
            cols = 2 if len(leaves) > 6 else 1
            r_per_c = (len(leaves) + cols - 1) // cols
            bus_x0 = px + pw + SIDE_BUS_OFFSET
            for idx_l, lv in enumerate(leaves):
                lx, ly, lw, lh = all_node_rects[lv]
                l_cy = ly + lh * 0.5
                lc = idx_l // r_per_c
                if lc == 0:
                    pts = [
                        [round(px + pw, 1), round(p_cy, 1)],
                        [round(bus_x0, 1), round(p_cy, 1)],
                        [round(bus_x0, 1), round(l_cy, 1)],
                        [round(lx, 1), round(l_cy, 1)],
                    ]
                else:
                    bus_x1 = lx - LEAF_GAP_X * 0.5
                    top_y = py - 8.0
                    pts = [
                        [round(px + pw, 1), round(p_cy, 1)],
                        [round(bus_x0, 1), round(p_cy, 1)],
                        [round(bus_x0, 1), round(top_y, 1)],
                        [round(bus_x1, 1), round(top_y, 1)],
                        [round(bus_x1, 1), round(l_cy, 1)],
                        [round(lx, 1), round(l_cy, 1)],
                    ]
                all_routed_edges.append({"from": u, "to": lv, "kind": "side", "points": pts})

        # Route 2: Internal bundle entry & exit rails (completely inside bundle bounding box, 0 crossing!)
        for bid, binfo in bundles.items():
            bx, by, bw, bh = macro_rect[bid]
            cx = bx + bw * 0.5
            top_rail_y = by + 6.0
            bot_rail_y = by + bh - 6.0
            left_rail_x = bx + 3.0
            right_rail_x = bx + bw - 3.0
            cols = binfo["cols"]
            r_per_c = binfo["rows"]

            for idx_m, mem in enumerate(binfo["members"]):
                mx, my, mw, mh = all_node_rects[mem]
                m_cy = my + mh * 0.5
                bc = idx_m // r_per_c
                if cols == 1:
                    # Enter from top center -> left rail -> card left; exit card right -> right rail -> bottom center
                    in_pts = [
                        [round(cx, 1), round(by, 1)],
                        [round(cx, 1), round(top_rail_y, 1)],
                        [round(left_rail_x, 1), round(top_rail_y, 1)],
                        [round(left_rail_x, 1), round(m_cy, 1)],
                        [round(mx, 1), round(m_cy, 1)],
                    ]
                    out_pts = [
                        [round(mx + mw, 1), round(m_cy, 1)],
                        [round(right_rail_x, 1), round(m_cy, 1)],
                        [round(right_rail_x, 1), round(bot_rail_y, 1)],
                        [round(cx, 1), round(bot_rail_y, 1)],
                        [round(cx, 1), round(by + bh, 1)],
                    ]
                else:
                    # 2-column symmetric bracket: col0 enters left rail & exits center-left? Even cleaner:
                    # Both columns enter from outer rails (col0 left, col1 right) and converge cleanly to center spine!
                    mid_spine_x = bx + 12.0 + BUNDLE_ITEM_W + BUNDLE_GAP_X * 0.5
                    if bc == 0:
                        in_pts = [
                            [round(cx, 1), round(by, 1)],
                            [round(cx, 1), round(top_rail_y, 1)],
                            [round(left_rail_x, 1), round(top_rail_y, 1)],
                            [round(left_rail_x, 1), round(m_cy, 1)],
                            [round(mx, 1), round(m_cy, 1)],
                        ]
                        out_pts = [
                            [round(mx + mw, 1), round(m_cy, 1)],
                            [round(mid_spine_x, 1), round(m_cy, 1)],
                            [round(mid_spine_x, 1), round(by + bh, 1)],
                        ]
                    else:
                        in_pts = [
                            [round(cx, 1), round(by, 1)],
                            [round(cx, 1), round(top_rail_y, 1)],
                            [round(right_rail_x, 1), round(top_rail_y, 1)],
                            [round(right_rail_x, 1), round(m_cy, 1)],
                            [round(mx + mw, 1), round(m_cy, 1)],
                        ]
                        out_pts = [
                            [round(mx, 1), round(m_cy, 1)],
                            [round(mid_spine_x, 1), round(m_cy, 1)],
                            [round(mid_spine_x, 1), round(by + bh, 1)],
                        ]
                all_routed_edges.append({"from": binfo["parent"], "to": mem, "kind": "side", "points": in_pts})
                all_routed_edges.append({"from": mem, "to": binfo["child"], "kind": "bundle_out", "points": out_pts})

        # Helper to map macro endpoint to real node id for highlighting
        def real_from_id(mid):
            return bundles[mid]["members"][0] if mid in bundles else mid

        def real_to_id(mid):
            return bundles[mid]["members"][0] if mid in bundles else mid

        # Route 3: Adjacent-layer macro edges with VCG zero-crossing channel tracks
        for l_idx in range(max_l):
            adj_edges = []
            for u in layers_dict[l_idx]:
                for v in m_adj[u]:
                    if layer[v] == l_idx + 1:
                        adj_edges.append((u, v))
            if not adj_edges:
                continue

            # Group edges sharing same parent OR straight vertical edges
            non_straight = []
            for u, v in adj_edges:
                ux, uy, uw, uh = macro_rect[u]
                vx, vy, vw, vh = macro_rect[v]
                sx, sy = ux + uw * 0.5, uy + uh
                ex, ey = vx + vw * 0.5, vy
                if abs(sx - ex) < 1.5 and sy <= layer_bot_y[l_idx] + 1.0:
                    all_routed_edges.append({
                        "from": real_from_id(u),
                        "to": real_to_id(v),
                        "kind": "flow",
                        "points": [[round(sx, 1), round(sy, 1)], [round(ex, 1), round(ey, 1)]],
                    })
                else:
                    non_straight.append({"key": (u, v), "u": u, "v": v, "sx": sx, "sy": sy, "ex": ex, "ey": ey})

            if non_straight:
                # Merge same-parent edges into a single fan-out bus span if their VCG allows
                tracks, num_tracks = solve_channel_tracks(non_straight)
                gap_top = layer_bot_y[l_idx] + 12.0
                gap_bot = layer_top_y[l_idx + 1] - 14.0
                usable_h = max(10.0, gap_bot - gap_top)
                for eg in non_straight:
                    tr = tracks[eg["key"]]
                    frac = (tr + 1.0) / (num_tracks + 1.0)
                    mid_y = gap_top + usable_h * frac
                    pts = [
                        [round(eg["sx"], 1), round(eg["sy"], 1)],
                        [round(eg["sx"], 1), round(mid_y, 1)],
                        [round(eg["ex"], 1), round(mid_y, 1)],
                        [round(eg["ex"], 1), round(eg["ey"], 1)],
                    ]
                    all_routed_edges.append({
                        "from": real_from_id(eg["u"]),
                        "to": real_to_id(eg["v"]),
                        "kind": "flow",
                        "points": pts,
                    })

        # Route 4: Remaining multi-layer skip edges -> safe outer gutter lanes
        skip_edges = [(u, v) for u in macro_nodes for v in m_adj[u] if layer[v] > layer[u] + 1]
        left_lane = 0
        right_lane = 0
        for u, v in skip_edges:
            ux, uy, uw, uh = macro_rect[u]
            vx, vy, vw, vh = macro_rect[v]
            sx, sy = ux + uw * 0.5, uy + uh
            ex, ey = vx + vw * 0.5, vy
            lu, lv = layer[u], layer[v]

            dist_l = abs(sx - comp_min_x) + abs(ex - comp_min_x)
            dist_r = abs(comp_max_x - sx) + abs(comp_max_x - ex)
            if dist_l <= dist_r:
                gutter_x = comp_min_x - 26.0 - left_lane * 14.0
                left_lane += 1
                comp_min_x = min(comp_min_x, gutter_x)
            else:
                gutter_x = comp_max_x + 26.0 + right_lane * 14.0
                right_lane += 1
                comp_max_x = max(comp_max_x, gutter_x)

            exit_y = layer_bot_y[lu] + 8.0 + (left_lane + right_lane) * 3.0
            enter_y = layer_top_y[lv] - 10.0 - (left_lane + right_lane) * 3.0
            pts = [
                [round(sx, 1), round(sy, 1)],
                [round(sx, 1), round(exit_y, 1)],
                [round(gutter_x, 1), round(exit_y, 1)],
                [round(gutter_x, 1), round(enter_y, 1)],
                [round(ex, 1), round(enter_y, 1)],
                [round(ex, 1), round(ey, 1)],
            ]
            all_routed_edges.append({
                "from": real_from_id(u),
                "to": real_to_id(v),
                "kind": "skip",
                "points": pts,
            })

        global_min_x = min(global_min_x, comp_min_x)
        global_max_x = max(global_max_x, comp_max_x)
        cursor_y = layer_bot_y[max_l] + COMP_GAP_Y

    if global_min_x == float("inf"):
        global_min_x = 0.0
        global_max_x = FLOW_W
    shift_x = GRAPH_PAD_X - global_min_x

    for n in gnodes:
        n["x"] = round(n["x"] + shift_x, 1)
    for re_edge in all_routed_edges:
        for pt in re_edge["points"]:
            pt[0] = round(pt[0] + shift_x, 1)

    content_w = round((global_max_x - global_min_x) + GRAPH_PAD_X * 2.0, 1)
    content_h = round(max(320.0, cursor_y - COMP_GAP_Y + GRAPH_PAD_Y), 1)

    # Geometric quality audit
    rects_shifted = {n["id"]: (n["x"], n["y"], n["w"], n["h"]) for n in gnodes}
    nids = list(rects_shifted.keys())
    overlaps = 0
    for i in range(len(nids)):
        x1, y1, w1, h1 = rects_shifted[nids[i]]
        for j in range(i + 1, len(nids)):
            x2, y2, w2, h2 = rects_shifted[nids[j]]
            if x1 < x2 + w2 and x1 + w1 > x2 and y1 < y2 + h2 and y1 + h1 > y2:
                overlaps += 1

    edge_collisions = 0
    for re_edge in all_routed_edges:
        pts = re_edge["points"]
        endpoints = {re_edge["from"], re_edge["to"]}
        for k in range(len(pts) - 1):
            ax, ay = pts[k]
            bx, by = pts[k + 1]
            smin_x, smax_x = min(ax, bx), max(ax, bx)
            smin_y, smax_y = min(ay, by), max(ay, by)
            for nid, (rx, ry, rw, rh) in rects_shifted.items():
                if nid in endpoints:
                    continue
                if smax_x > rx + 1.0 and smin_x < rx + rw - 1.0 and smax_y > ry + 1.0 and smin_y < ry + rh - 1.0:
                    edge_collisions += 1

    return content_w, content_h, all_routed_edges, {"overlaps": overlaps, "edge_collisions": edge_collisions}


def main():
    parser = argparse.ArgumentParser(description="Generate v2.1 character-centric Infant God story graph JSON.")
    parser.add_argument("--yarn-dir", default=DEFAULT_YARN_DIR)
    parser.add_argument("--out", default=DEFAULT_OUT_PATH)
    args = parser.parse_args()

    nodes = parse_and_clean_yarn(args.yarn_dir)

    groups = collections.defaultdict(list)
    for n in nodes:
        groups[(n["route"], n["subGroup"])].append(n)

    subgroup_layouts = {}
    total_overlaps = 0
    total_collisions = 0
    total_routed_edges = 0
    max_sub_nodes = 0
    max_width = 0.0

    for (r, sg), gnodes in groups.items():
        cw, ch, routed, metrics = layout_and_route_subgroup(gnodes)
        subgroup_layouts[f"{r}|{sg}"] = {
            "width": cw,
            "height": ch,
            "routedEdges": routed,
        }
        total_overlaps += metrics["overlaps"]
        total_collisions += metrics["edge_collisions"]
        total_routed_edges += len(routed)
        max_sub_nodes = max(max_sub_nodes, len(gnodes))
        max_width = max(max_width, cw)

    for n in nodes:
        n.pop("order", None)

    sub_counts = collections.Counter((n["route"], n["subGroup"]) for n in nodes)
    sub_chars = {}
    for n in nodes:
        key = (n["route"], n["subGroup"])
        if key not in sub_chars:
            sub_chars[key] = n["character"]

    routes_out = []
    for rid, tier, icon_char in ROUTE_DEFS:
        preferred = SUBGROUP_ORDER.get(rid, [])
        existing_sgs = [sg for (r, sg) in sub_counts.keys() if r == rid]
        ordered_sgs = [sg for sg in preferred if sg in existing_sgs]
        for sg in sorted(existing_sgs):
            if sg not in ordered_sgs:
                ordered_sgs.append(sg)
        sg_list = [
            {"id": sg, "count": sub_counts[(rid, sg)], "character": sub_chars[(rid, sg)]}
            for sg in ordered_sgs
        ]
        routes_out.append(
            {
                "id": rid,
                "tier": tier,
                "iconChar": icon_char,
                "count": sum(s["count"] for s in sg_list),
                "subGroups": sg_list,
            }
        )

    payload = {
        "version": 2,
        "totalNodes": len(nodes),
        "routes": routes_out,
        "layouts": subgroup_layouts,
        "nodes": nodes,
    }

    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    with open(args.out, "w", encoding="utf-8") as fh:
        json.dump(payload, fh, ensure_ascii=False, separators=(",", ":"))

    size_kb = os.path.getsize(args.out) / 1024.0
    print(f"Generated v2.1 {args.out}: {len(nodes)} playable nodes, {total_routed_edges} routed edges, {size_kb:.1f} KB")
    print(f"Geometry Audit: node_overlaps={total_overlaps}, edge_card_collisions={total_collisions}, max_nodes={max_sub_nodes}, max_width={max_width:.0f}px")


if __name__ == "__main__":
    main()

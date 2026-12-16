#!/usr/bin/env python3
"""Mechanical scorer for an AGENTS.md hierarchy. Stdlib only, read-only.

Usage:
  python3 score_agents.py <repo> [--json] [--candidates] [--min 85]

Exit codes: 0 = score >= --min, 1 = below, 2 = no AGENTS.md found / bad input.
Scores existence and structure, not usefulness. A human/agent review pass
(see references/rubric.md) still judges no-ops, harmful precision and pointer wording.
"""
import argparse, fnmatch, json, os, re, sys

SKIP_DIRS = {".git", "node_modules", "dist", "build", ".next", ".turbo", ".venv", "venv",
             "__pycache__", "coverage", ".cache", "out", "target", ".pnpm-store"}
SKILL_PARENTS = {".claude", ".agents", ".opencode", ".pi", ".codex", ".cursor"}
SRC_EXT = {".ts", ".tsx", ".js", ".jsx", ".vue", ".svelte", ".astro", ".py", ".go", ".rs", ".java", ".kt", ".cs", ".css", ".scss"}
FE_DEPS = {"react", "next", "vue", "nuxt", "svelte", "@sveltejs/kit", "astro", "solid-js", "@angular/core", "vite", "tailwindcss"}
DS_ROLE = re.compile(r"(^|[-_/@])(ui|design|design-system|tokens?|theme|components?|styles?|storybook)($|[-_/])", re.I)
BUILTIN_PM = {"install", "i", "add", "remove", "rm", "dlx", "exec", "create", "init", "update", "up", "upgrade", "why", "ls",
              "list", "outdated", "audit", "publish", "pack", "link", "unlink", "store", "env", "rebuild", "prune", "dedupe",
              "fetch", "patch", "import", "config", "set", "get", "bin", "root", "ci", "cache", "login", "logout", "whoami",
              "version", "view", "info", "help", "x", "approve-builds"}
VALUE_FLAGS = {"--filter", "-F", "--prefix", "-C", "--workspace", "--cwd", "--dir"}
GENERIC = ["best practices", "clean code", "readable code", "maintainable code", "high quality", "as needed", "and so on", "etc.",
           "be careful", "write good", "follow conventions"]
PLACEHOLDER = re.compile(r"\bTODO\b|\bTBD\b|\bFIXME\b|\{\{[^}]*\}\}|\[(?:path|command|project|name|your[^\]]*)\]", re.I)
NEG = re.compile(r"^\s*(?:[-*]|\d+\.)\s*(?:\*\*)?(?:don'?t|do not|never|no\b|avoid|không|cấm|đừng)\b", re.I)
PATH_EXT = (".md", ".ts", ".tsx", ".js", ".jsx", ".json", ".yml", ".yaml", ".css", ".toml", ".py", ".sh", ".mjs", ".cjs", ".go", ".rs")


def walk(root):
    for d, dirs, files in os.walk(root):
        rel = os.path.relpath(d, root)
        # .vaults/skills chứa skill bên thứ ba tải về; phần còn lại của .vaults (reports...) là tài liệu của repo.
        dirs[:] = [x for x in dirs if x not in SKIP_DIRS
                   and not (x == "skills" and (os.path.basename(d) in SKILL_PARENTS or rel == ".vaults"))]
        yield d, rel, dirs, files


USE_PROPOSED = False


def read(p):
    if USE_PROPOSED and os.path.exists(p + ".proposed"):
        p = p + ".proposed"
    try:
        with open(p, encoding="utf-8", errors="replace") as f:
            return f.read()
    except OSError:
        return ""


def has(files, name):
    return name in files or (USE_PROPOSED and name + ".proposed" in files)


def load_pkgs(root):
    pk = {}
    for d, rel, _, files in walk(root):
        if "package.json" in files:
            try:
                pk[rel] = json.loads(read(os.path.join(d, "package.json")))
            except ValueError:
                pk[rel] = {}
    return pk


def make_targets(root):
    t = set()
    for d, rel, _, files in walk(root):
        for f in files:
            if f in ("Makefile", "makefile", "GNUmakefile"):
                t |= set(re.findall(r"^([A-Za-z0-9_.-]+)\s*:(?!=)", read(os.path.join(d, f)), re.M))
    return t


def fe_repo(root, pkgs):
    for p in pkgs.values():
        deps = set((p.get("dependencies") or {})) | set((p.get("devDependencies") or {}))
        if deps & FE_DEPS:
            return True
    return any(os.path.exists(os.path.join(root, x)) for x in ("PRODUCT.md", "DESIGN.md", ".impeccable")) or \
        any(f.endswith((".tsx", ".vue", ".svelte", ".astro")) for _, _, _, fs in walk(root) for f in fs)


def candidate_scores(root, pkgs):
    out = {}
    for d, rel, dirs, files in walk(root):
        if rel == ".":
            continue
        n = sum(len(fs) for _, _, _, fs in walk(d))
        sub = len(dirs)
        pj = pkgs.get(rel)
        boundary = bool(pj is not None or any(f in files for f in ("pyproject.toml", "go.mod", "Cargo.toml", "Makefile")))
        scripts = len((pj or {}).get("scripts") or {})
        config = any(f.startswith(("tsconfig", "vite.config", "next.config", "tailwind.config", ".eslintrc", "eslint.config")) for f in files) \
            or ".storybook" in dirs
        name = (pj or {}).get("name", "") + "/" + rel
        tsx = sum(1 for _, _, _, fs in walk(d) for f in fs if f.endswith((".tsx", ".vue", ".svelte", ".astro")))
        deps = set((pj or {}).get("dependencies") or {}) | set((pj or {}).get("devDependencies") or {})
        ds = bool(boundary and DS_ROLE.search(name))
        fe_app = bool(boundary and not ds and (deps & FE_DEPS or tsx >= 2))
        s = 3 if n > 20 else 1 if n >= 10 else 0
        s += 2 if sub > 5 else 0
        s += 2 if boundary else 0
        s += 2 if scripts >= 1 else 0
        s += 1 if config else 0
        s += 3 if ds else 0
        s += 3 if fe_app else 0
        out[rel] = {"score": s, "files": n, "boundary": boundary, "ds_role": ds, "fe_app": fe_app, "scripts": scripts}
    return out


def refs_in(text):
    for m in re.finditer(r"`([^`\n]+)`", text):
        yield m.group(1).strip(), text.count("\n", 0, m.start()) + 1
    for m in re.finditer(r"\]\(([^)\s]+)\)", text):
        yield m.group(1).strip(), text.count("\n", 0, m.start()) + 1
    for m in re.finditer(r"(?<![\w/@.])@([\w./-]+\.md)\b", text):
        yield "@" + m.group(1), text.count("\n", 0, m.start()) + 1


def check_ref(tok, adir, root, scripts, targets, allfiles):
    """Return True/False if verifiable, None if not a checkable reference."""
    if tok.startswith(("http://", "https://", "mailto:", "#")) or len(tok) > 160:
        return None
    parts = tok.split()
    if parts and parts[0] in ("pnpm", "npm", "yarn", "bun"):
        i, args = 1, parts
        while i < len(args) and args[i].startswith("-"):
            i += 2 if args[i] in VALUE_FLAGS else 1
        if i >= len(args):
            return None
        cmd = args[i]
        if cmd in ("run", "run-script"):
            return (args[i + 1] in scripts) if i + 1 < len(args) else None
        if cmd in BUILTIN_PM:
            return None
        return cmd in scripts
    if parts and parts[0] == "make" and len(parts) > 1 and not parts[1].startswith("-"):
        return parts[1] in targets
    if " " in tok or any(c in tok for c in "<>${}|;&"):
        return None
    if tok.startswith("www."):
        return None  # tên miền, không phải file
    tok = re.sub(r":\d+(?:-\d+)?$", "", tok)  # `path:12` hoặc `path:12-20` là tham chiếu file:dòng
    if tok in PATH_EXT:
        return None  # nhắc đến đuôi file (`.py`), không phải đường dẫn
    if tok.startswith("/") and not tok.endswith(PATH_EXT):
        return None  # route HTTP (`/api`, `/docs`) hoặc slash command (`/code-review`), không phải file
    t = tok[1:] if tok.startswith("@") and ("." in tok or tok.count("/") > 1 and tok.endswith(PATH_EXT)) else tok
    if t.startswith("@") and "/" in t and not t.endswith(PATH_EXT):
        return None  # npm scope like @acme/ui
    if not ("/" in t or t.endswith(PATH_EXT)):
        return None
    t = t.split("#")[0].lstrip("./") if t.startswith("./") else t.split("#")[0]
    if not t:
        return None
    for base in (adir, root):
        if "*" not in t and (os.path.exists(os.path.join(base, t))
                             or (USE_PROPOSED and os.path.exists(os.path.join(base, t) + ".proposed"))):
            return True
    for rp in allfiles:  # relative mention: match by suffix or glob anywhere in the repo
        if "*" in t:
            if fnmatch.fnmatch(rp, t) or fnmatch.fnmatch(rp, "*/" + t):
                return True
        elif rp == t or rp.endswith("/" + t):
            return True
    return False


def norm(line):
    return re.sub(r"\s+", " ", re.sub(r"^\s*(?:[-*]|\d+\.)\s*", "", line)).strip().lower()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("repo")
    ap.add_argument("--json", action="store_true")
    ap.add_argument("--candidates", action="store_true")
    ap.add_argument("--min", type=int, default=85)
    ap.add_argument("--use-proposed", action="store_true", help="score <file>.proposed in place of <file> (or alone, if <file> is absent)")
    a = ap.parse_args()
    global USE_PROPOSED
    USE_PROPOSED = a.use_proposed
    root = os.path.abspath(a.repo)
    if not os.path.isdir(root):
        print("not a directory:", root, file=sys.stderr); return 2

    pkgs = load_pkgs(root)
    scripts = {s for p in pkgs.values() for s in (p.get("scripts") or {})}
    targets = make_targets(root)
    fe = fe_repo(root, pkgs)
    cands = candidate_scores(root, pkgs)
    if a.candidates:
        for k, v in sorted(cands.items(), key=lambda kv: -kv[1]["score"])[:15]:
            print(f"{v['score']:>3}  {k}  {v}")

    allfiles = [os.path.normpath(os.path.join(rel, f)) for _, rel, _, fs in walk(root) for f in fs]
    if USE_PROPOSED:  # file đề xuất (`x.md.proposed`) coi như đã tồn tại để dòng trỏ tới nó không bị báo sai
        allfiles += [f[: -len(".proposed")] for f in allfiles if f.endswith(".proposed")]
    files = {}
    for d, rel, _, fs in walk(root):
        if has(fs, "AGENTS.md"):
            files[os.path.normpath(os.path.join(rel, "AGENTS.md"))] = read(os.path.join(d, "AGENTS.md"))
    if not files:
        n = sum(1 for x in allfiles if x.endswith("CLAUDE.md"))
        print("No AGENTS.md found under", root + (f" ({n} CLAUDE.md present: AGENTS.md should be canonical, CLAUDE.md a shim)" if n else ""), file=sys.stderr)
        return 2
    rootf = files.get("AGENTS.md", "")
    nested = [k for k in files if k != "AGENTS.md"]
    F = []  # findings: (severity, file, line, msg)
    pts = {}

    # 1 verifiable refs (25)
    tot = ok = 0
    for k, t in files.items():
        adir = os.path.join(root, os.path.dirname(k))
        tl = t.splitlines()
        heads, cur = [], ""
        for l in tl:
            if l.startswith("#"):
                cur = l.lower()
            heads.append(cur)
        for tok, ln in refs_in(t):
            if ln <= len(heads) and re.search(r"gotcha|known issue|lưu ý", heads[ln - 1]):
                continue  # a Gotchas section may name things that are broken or absent
            if re.search(r"does not exist|doesn't exist|not exist|missing|chưa có|không tồn tại", tl[ln - 1] if ln <= len(tl) else "", re.I):
                continue  # line states the thing is absent on purpose
            r = check_ref(tok, adir, root, scripts, targets, allfiles)
            if r is None:
                continue
            if r and tok.startswith("@"):
                tgt = next((os.path.join(root, x) for x in allfiles if x == tok[1:] or x.endswith("/" + tok[1:])), None)
                nlines = len(read(tgt).splitlines()) if tgt else 0
                if nlines > 80:
                    F.append(("warn", k, ln, f"`{tok}` import loads {nlines} lines every session: use a pointer with a trigger"))
            tot += 1; ok += r
            if not r and "*" in tok:
                tot -= 1; ok -= 1  # a glob that matches nothing may describe files to create
                F.append(("warn", k, ln, f"glob `{tok}` matches no file (fine if it describes files to create)"))
            elif not r:
                F.append(("error", k, ln, f"unverifiable reference `{tok}`"))
    pts["verifiable_refs"] = (25, 25 * (ok / tot) if tot else 12.5)
    if tot == 0:
        F.append(("warn", "AGENTS.md", 0, "no checkable path/command references: instructions carry no evidence"))

    # 2 budget (15): per-file size + chain bytes
    bud = 15.0
    for k, t in files.items():
        n = len([x for x in t.splitlines()])
        lim, hard = (150, 200) if k == "AGENTS.md" else (80, 120)
        if n > hard or len(t) > 40000:
            bud -= 4; F.append(("error", k, 0, f"{n} lines / {len(t)} chars exceeds hard limit {hard} lines / 40000 chars"))
        elif n > lim:
            bud -= 1.5; F.append(("warn", k, 0, f"{n} lines exceeds target {lim}"))
    for k in nested:
        chain = 0; parts = os.path.dirname(k).split(os.sep)
        for i in range(len(parts) + 1):
            p = os.path.normpath(os.path.join(*parts[:i], "AGENTS.md")) if i else "AGENTS.md"
            chain += len(files.get(p, "").encode())
        if chain > 32768:
            bud -= 3; F.append(("error", k, 0, f"root-to-leaf chain {chain} bytes > 32768"))
        elif chain > 16384:
            bud -= 1; F.append(("warn", k, 0, f"root-to-leaf chain {chain} bytes > 16384 target"))
    pts["budget"] = (15, max(bud, 0))

    # 3 placement (20)
    pl = 20.0
    if "AGENTS.md" not in files:
        pl -= 10; F.append(("error", ".", 0, "root AGENTS.md missing"))
    for k in nested:
        d = os.path.dirname(k); c = cands.get(d, {"score": 0})
        body = len([x for x in files[k].splitlines() if x.strip() and not x.lstrip().startswith("#")])
        if c["score"] < 7:
            pl -= 3; F.append(("warn", k, 0, f"placement score {c['score']} < 7: parent should cover this directory"))
        if body < 5:
            pl -= 2; F.append(("warn", k, 0, f"only {body} content lines (<5): inline into nearest parent"))
        if d not in rootf and (d + "/") not in rootf:
            pl -= 2; F.append(("warn", k, 0, "root map does not mention this directory (orphan)"))
    for d, c in cands.items():
        if c["score"] >= 7 and not any(os.path.dirname(k) == d for k in nested):
            glob_cover = os.path.dirname(d) and (os.path.dirname(d) + "/*") in rootf
            if d in rootf or (d + "/") in rootf or glob_cover:
                # ≥7 điểm chỉ là điều kiện cần; root map nêu rõ thư mục (hoặc glob cha) = quyết định "không qua delta test"
                F.append(("warn", d, 0, f"placement score {c['score']} >= 7, covered by root map (confirm delta test < 5 distinct lines)"))
            else:
                pl -= 3; F.append(("warn", d, 0, f"placement score {c['score']} >= 7 but no AGENTS.md here and root map does not cover it"))
    pts["placement"] = (20, max(pl, 0))

    # 4 writing (20)
    wr = 20.0
    for k, t in files.items():
        lines = t.splitlines()
        ph = [i + 1 for i, l in enumerate(lines) if PLACEHOLDER.search(l)]
        if ph:
            wr -= min(4, len(ph)); F.append(("error", k, ph[0], f"{len(ph)} placeholder(s) left in file"))
        gen = [g for g in GENERIC if g in t.lower()]
        if gen:
            wr -= min(3, len(gen)); F.append(("warn", k, 0, "generic phrase(s): " + ", ".join(gen)))
        instr = [l for l in lines if re.match(r"^\s*(?:[-*]|\d+\.)\s", l)]
        neg = [l for l in instr if NEG.match(l)]
        if len(instr) >= 6 and len(neg) / len(instr) > 0.35:
            wr -= 3; F.append(("warn", k, 0, f"{len(neg)}/{len(instr)} instructions are prohibitions: state the target behaviour instead"))
    design_lines = set()
    for df in ("DESIGN.md", "PRODUCT.md"):
        design_lines |= {norm(l) for l in read(os.path.join(root, df)).splitlines() if len(norm(l)) >= 40}
    for k in files:
        mine = [(i + 1, norm(l)) for i, l in enumerate(files[k].splitlines()) if len(norm(l)) >= 35]
        parents = [os.path.normpath(os.path.join(*os.path.dirname(k).split(os.sep)[:i], "AGENTS.md")) if i else "AGENTS.md"
                   for i in range(len(os.path.dirname(k).split(os.sep)))] if k != "AGENTS.md" else []
        pset = {norm(l) for p in parents for l in files.get(p, "").splitlines()}
        dup = [i for i, n in mine if n in pset]
        if dup:
            wr -= min(4, len(dup)); F.append(("warn", k, dup[0], f"{len(dup)} line(s) repeat a parent AGENTS.md"))
        dd = [i for i, n in mine if n in design_lines]
        if dd:
            wr -= min(3, len(dd)); F.append(("warn", k, dd[0], f"{len(dd)} line(s) copy DESIGN.md/PRODUCT.md: point to the file instead"))
    pts["writing"] = (20, max(wr, 0))

    # 5 interop (10)
    io = 10.0
    cm = [os.path.join(d, "CLAUDE.md") for d, _, _, fs in walk(root) if has(fs, "CLAUDE.md")]
    if cm:
        rootcm = os.path.join(root, "CLAUDE.md")
        if "@AGENTS.md" not in read(rootcm):
            io -= 5; F.append(("error", "CLAUDE.md", 0, "CLAUDE.md exists but root lacks `@AGENTS.md`: Claude Code will not read AGENTS.md"))
        for k in nested:
            sh = os.path.join(root, os.path.dirname(k), "CLAUDE.md")
            if "@AGENTS.md" not in read(sh):
                io -= 2; F.append(("warn", k, 0, "nested AGENTS.md has no CLAUDE.md `@AGENTS.md` shim: will not load on demand while a project CLAUDE.md exists"))
    pts["interop"] = (10, max(io, 0))

    # 6 FE / Impeccable / Superpowers native (10)
    fn = None
    if fe:
        fn = 10.0
        have_ctx = [f for f in ("PRODUCT.md", "DESIGN.md") if os.path.exists(os.path.join(root, f))]
        if len(have_ctx) < 2:
            fn -= 3; F.append(("error", ".", 0, "Impeccable context missing (" + ", ".join(sorted({"PRODUCT.md", "DESIGN.md"} - set(have_ctx))) + "): run /impeccable init and /impeccable document first"))
        for f in have_ctx:
            if f not in rootf:
                fn -= 1.5; F.append(("error", "AGENTS.md", 0, f"root does not point to {f}"))
        if os.path.isdir(os.path.join(root, ".impeccable", "surfaces")) and ".impeccable/surfaces" not in rootf:
            fn -= 1.5; F.append(("warn", "AGENTS.md", 0, "root does not point to .impeccable/surfaces"))
        detect_scripts = {n for p in pkgs.values() for n, v in (p.get("scripts") or {}).items() if "impeccable detect" in str(v)}
        detect_ok = re.search(r"impeccable\s+detect", rootf) or any(re.search(r"(?<![\w:-])" + re.escape(n) + r"(?![\w:-])", rootf) for n in detect_scripts)
        if not detect_ok:
            fn -= 1.5; F.append(("warn", "AGENTS.md", 0, "root lacks the `npx impeccable detect` check command"))
        if not re.search(r"/?impeccable\s+(document|init)", rootf):
            fn -= 1; F.append(("warn", "AGENTS.md", 0, "root does not say how DESIGN.md is refreshed (`/impeccable document`)"))
        uses_sp = os.path.isdir(os.path.join(root, "docs", "superpowers")) or re.search(r"superpowers", rootf, re.I)
        if uses_sp and not re.search(r"\btdd\b|test[- ]first|failing test|superpowers|test-driven", rootf, re.I):
            fn -= 1; F.append(("warn", "AGENTS.md", 0, "root does not state the test-first / Superpowers workflow"))
        if not re.search(r"typecheck|lint|test", rootf, re.I):
            fn -= 1.5; F.append(("warn", "AGENTS.md", 0, "root lists no verification commands"))
        pts["fe_native"] = (10, max(fn, 0))

    got = sum(v[1] for v in pts.values()); mx = sum(v[0] for v in pts.values())
    score = round(100 * got / mx)
    res = {"repo": root, "score": score, "fe_repo": fe, "files": sorted(files),
           "breakdown": {k: {"max": v[0], "got": round(v[1], 1)} for k, v in pts.items()},
           "findings": [{"severity": s, "file": f, "line": l, "msg": m} for s, f, l, m in F]}
    if a.json:
        print(json.dumps(res, ensure_ascii=False, indent=1))
    else:
        print(f"SCORE {score}/100  ({'FE repo' if fe else 'non-FE repo'}, {len(files)} AGENTS.md)  min={a.min}")
        for k, v in res["breakdown"].items():
            print(f"  {k:<16}{v['got']:>5}/{v['max']}")
        for s, f, l, m in sorted(F, key=lambda x: (x[0] != "error", x[1])):
            print(f"  [{s}] {f}{':' + str(l) if l else ''}  {m}")
    return 0 if score >= a.min else 1


if __name__ == "__main__":
    sys.exit(main())

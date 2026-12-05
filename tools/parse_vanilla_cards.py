# -*- coding: utf-8 -*-
import os, re, json, io, csv
from collections import Counter, defaultdict

SRC = r"_reference\sts2_decompiled\MegaCrit.Sts2.Core.Models.Cards"
POOLS = r"_reference\sts2_decompiled\MegaCrit.Sts2.Core.Models.CardPools"
# 读写都在 _scratch/vanilla（根目录不放临时文件；_scratch 已被 .gitignore 忽略）
DATA = os.path.join("_scratch", "vanilla", "gamedata")
os.makedirs(DATA, exist_ok=True)
files = [f for f in os.listdir(SRC) if f.endswith(".cs")]
cls_re = re.compile(r"public\s+(?:sealed\s+|abstract\s+|partial\s+)*class\s+(\w+)\s*:\s*([\w\.<>]+)")
base_re = re.compile(r":\s*base\s*\(([^)]*)\)", re.S)
kw_re = re.compile(r"CardKeyword\.(\w+)")

info = {}
for f in files:
    txt = open(os.path.join(SRC, f), encoding="utf-8", errors="replace").read()
    m = cls_re.search(txt)
    if not m: continue
    cls, parent = m.group(1), m.group(2)
    bm = base_re.search(txt)
    info[cls] = dict(cls=cls, parent=parent,
                     args=[a.strip() for a in bm.group(1).split(",")] if bm else [],
                     keywords=sorted(set(kw_re.findall(txt))),
                     has_upgrade="protected override void OnUpgrade" in txt,
                     n_calc=len(re.findall(r"Calculated", txt)))

# pool mapping
pool_of = {}
pool_sizes = {}
for f in os.listdir(POOLS):
    if not f.endswith(".cs"): continue
    pname = f[:-3]
    txt = open(os.path.join(POOLS, f), encoding="utf-8", errors="replace").read()
    cards = re.findall(r"ModelDb\.Card<(\w+)>\(\)", txt)
    pool_sizes[pname] = len(cards)
    gate = "FilterThroughEpochs" in txt
    for c in cards: pool_of.setdefault(c, pname)

def resolve(cls, key, depth=0):
    d = info.get(cls)
    if not d or depth > 4: return None
    a = d["args"]
    if key == "cost":
        if a and re.fullmatch(r"-?\d+", a[0]): return int(a[0])
        return None
    if key == "type":
        for x in a:
            if x.startswith("CardType."): return x.split(".")[1]
    if key == "rarity":
        for x in a:
            if x.startswith("CardRarity."): return x.split(".")[1]
    if key == "target":
        for x in a:
            if x.startswith("TargetType."): return x.split(".")[1]
    if key == "keywords":
        if d["keywords"]: return d["keywords"]
        return resolve(d["parent"], "keywords", depth+1) or []
    return None

def slugify(n): return re.sub(r"(?<!^)(?=[A-Z])", "_", n).upper()

zh = json.load(open(os.path.join(DATA, "localization__zhs__cards.json"), encoding="utf-8"))
en = json.load(open(os.path.join(DATA, "localization__eng__cards.json"), encoding="utf-8"))

rows = []
for cls, d in sorted(info.items()):
    s = slugify(cls)
    rows.append(dict(cls=cls, slug=s, pool=pool_of.get(cls, ""),
        cost=resolve(cls,"cost"), type=resolve(cls,"type"), rarity=resolve(cls,"rarity"),
        target=resolve(cls,"target") or "", keywords="|".join(resolve(cls,"keywords") or []),
        zh=zh.get(s+".title",""), en=en.get(s+".title",""),
        zh_desc=zh.get(s+".description","").replace("\n"," ⏎ "),
        en_desc=en.get(s+".description","").replace("\n"," ⏎ "),
        parent=d["parent"], has_upgrade=d["has_upgrade"], n_calc=d["n_calc"]))
by = {r["cls"]: r for r in rows}
for r in rows:
    if not r["zh"]:
        p = r["parent"]; seen=set()
        while p in by and p not in seen:
            seen.add(p)
            if by[p]["zh"]: r["zh"]=by[p]["zh"]; r["en"]=by[p]["en"]; r["zh_desc"]=by[p]["zh_desc"]; break
            p = by[p]["parent"]

with open(os.path.join("_scratch", "vanilla", "cards_db.csv"),"w",encoding="utf-8-sig",newline="") as fh:
    w=csv.DictWriter(fh, fieldnames=list(rows[0].keys())); w.writeheader(); w.writerows(rows)

out = io.StringIO()
out.write(f"cards={len(rows)} with_zh={sum(1 for r in rows if r['zh'])} mapped_pool={sum(1 for r in rows if r['pool'])}\n\n")
out.write("=== pool sizes (from CardPools/*.cs ModelDb.Card<T>() lists) ===\n")
for k,v in sorted(pool_sizes.items(), key=lambda x:-x[1]): out.write(f"{k}: {v}\n")
out.write("\n=== per-pool rarity/type/cost ===\n")
for p in sorted(pool_sizes, key=lambda x:-pool_sizes[x]):
    rs=[r for r in rows if r["pool"]==p]
    out.write(f"\n--- {p} (n={len(rs)}) ---\n")
    out.write("  rarity: " + ", ".join(f"{k}={v}" for k,v in Counter(r["rarity"] for r in rs).most_common()) + "\n")
    out.write("  type:   " + ", ".join(f"{k}={v}" for k,v in Counter(r["type"] for r in rs).most_common()) + "\n")
    out.write("  cost:   " + ", ".join(f"{k}:{v}" for k,v in sorted(Counter(r["cost"] for r in rs).items(), key=lambda x:(x[0] is None, x[0]))) + "\n")
    kw=Counter()
    for r in rs:
        for k in r["keywords"].split("|"):
            if k: kw[k]+=1
    if kw: out.write("  keywords: " + ", ".join(f"{k}={v}" for k,v in kw.most_common()) + "\n")
out.write("\n=== global keywords ===\n")
kw=Counter()
for r in rows:
    for k in r["keywords"].split("|"):
        if k: kw[k]+=1
out.write(", ".join(f"{k}={v}" for k,v in kw.most_common()) + "\n")
open(os.path.join("_scratch", "vanilla", "cards_stats.txt"),"w",encoding="utf-8").write(out.getvalue())
print("ok")

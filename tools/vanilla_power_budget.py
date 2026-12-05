# -*- coding: utf-8 -*-
import csv, io, re, os
from collections import defaultdict
rows = list(csv.DictReader(open(os.path.join("_scratch", "vanilla", "cards_db.csv"), encoding="utf-8-sig")))
by = {r["cls"]: r for r in rows}
SRC = r"_reference\sts2_decompiled\MegaCrit.Sts2.Core.Models.Cards"
def val(txt, kind):
    m = re.search(r"new " + kind + r"\((\d+)m?[,)]", txt)
    return int(m.group(1)) if m else None
out = io.StringIO()
buckets = defaultdict(list)
hit=0
for f in os.listdir(SRC):
    if not f.endswith(".cs"): continue
    cls = f[:-3]
    r = by.get(cls)
    if not r or r["pool"] not in ("IroncladCardPool","SilentCardPool","DefectCardPool","NecrobinderCardPool","RegentCardPool"): continue
    t = open(os.path.join(SRC,f), encoding="utf-8", errors="replace").read()
    d, b = val(t, "DamageVar"), val(t, "BlockVar")
    cost = int(r["cost"]); rar = r["rarity"]
    if d is not None and cost >= 0: buckets[("DMG", rar, cost)].append((d, r["zh"]))
    if b is not None and cost >= 0: buckets[("BLK", rar, cost)].append((b, r["zh"]))
for key in sorted(buckets):
    v = buckets[key]; vals=[x[0] for x in v]
    out.write(f"{key[0]} {key[1]:9s} cost={key[2]} n={len(v):2d} min={min(vals):2d} max={max(vals):3d} avg={sum(vals)/len(vals):5.1f}  " + ", ".join(f"{e[1]}={e[0]}" for e in v[:5]) + "\n")
open(os.path.join("_scratch", "vanilla", "power_budget.txt"),"w",encoding="utf-8").write(out.getvalue())
print("ok", sum(len(v) for v in buckets.values()))

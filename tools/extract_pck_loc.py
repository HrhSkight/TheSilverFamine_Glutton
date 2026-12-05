# -*- coding: utf-8 -*-
import struct, os, io, json

# 产物统一落在 _scratch/vanilla（工作区根目录不放临时文件；_scratch 已被 .gitignore 忽略）
OUT = os.path.join("_scratch", "vanilla", "gamedata")
os.makedirs(OUT, exist_ok=True)
p = r"F:\SteamLibrary\steamapps\common\Slay the Spire 2\SlayTheSpire2.pck"
FSIZE = os.path.getsize(p); FB = 112
TABLES = ["achievements","acts","afflictions","ancients","ascension","badges","bestiary","card_keywords","card_library","card_reward_ui","card_selection","cards","characters","combat_messages","credits","enchantments","encounters","epochs","eras","events","extensions","ftues","game_modes","game_over_screen","gameplay_ui","inspect_relic_screen","intents","main_menu_ui","map","merchant_room","modifiers","monsters","orbs","potion_lab","potions","powers","relic_collection","relics","rest_site_ui","rich_presence","run_history","settings_ui","static_hover_tips","stats_screen","timeline","vfx"]
out = io.StringIO()
D0 = 2156000000
f = open(p,"rb"); f.seek(D0); dbuf = f.read()
res = {}
miss = []
for lang in ("eng","zhs"):
    for t in TABLES:
        needle = f"localization/{lang}/{t}.json".encode()
        start = 0; got = False
        while True:
            o = dbuf.find(needle, start)
            if o < 0: break
            start = o + 1
            pend = o + len(needle)
            for pad in range(0, 25):
                q = pend + pad
                if q + 16 > len(dbuf): break
                off, size = struct.unpack_from("<QQ", dbuf, q)
                if not (0 <= off < FSIZE - FB and 0 < size < 3_000_000 and off + size <= FSIZE - FB): continue
                f.seek(off + FB); data = f.read(size)
                s = data.lstrip(b"\xef\xbb\xbf \r\n\t")
                if not s.startswith(b"{"): continue
                try: jj = json.loads(s.decode("utf-8"))
                except Exception: continue
                if not isinstance(jj, dict): continue
                res[(lang,t)] = (off, size, pad, len(jj))
                with open(os.path.join(OUT, f"localization__{lang}__{t}.json"), "wb") as g: g.write(s)
                got = True; break
            if got: break
        if not got: miss.append(f"{lang}/{t}")
out.write(f"ok={len(res)} miss={len(miss)}\n")
out.write("miss: " + ", ".join(miss) + "\n")
for k in sorted(res): out.write(f"{k[0]}/{k[1]}: keys={res[k][3]} size={res[k][1]} pad={res[k][2]}\n")
with open(os.path.join("_scratch", "vanilla", "pck_extract_log.txt"), "w", encoding="utf-8") as g: g.write(out.getvalue())
f.close(); print("done")

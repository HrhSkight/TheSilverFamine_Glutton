# -*- coding: utf-8 -*-
"""把原版贴图导出成普通 PNG，目录结构对齐 src/Glutton/Glutton/images/。

用法：
    python tools/export_vanilla_art.py            # 只统计，不写文件
    python tools/export_vanilla_art.py --write    # 真正写出

原理：
  1. pck 目录在文件末尾，条目格式 u32 path_len | path | u64 off | u64 size | md5 | u32 flags，
     flags=2 表示偏移相对 file_base(112)。
  2. pck 里没有原始 png，只有 Godot 导入产物 *.ctex；每个 *.png.import 里写着
     path.xxx="res://.godot/imported/<原名>.png-<md5>.ctex" 的映射。
  3. 普通 ctex = GST2 头(56B) + WebP，可交给 Pillow 解码；
     VRAM 压缩的（文件名带 .bptc）是块压缩数据，Pillow 解不了 —— 跳过，
     但仍从 GST2 头里读出宽高写进清单，保证"尺寸"这一项永不缺失。
"""

from __future__ import annotations

import argparse
import collections
import csv
import io
import os
import re
import struct
import sys

from PIL import Image

from bcn import decode_bc

try:
    from texture2ddecoder import decode_bc7  # type: ignore
except Exception:  # noqa: BLE001
    decode_bc7 = None

WORKSPACE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PCK = r"F:\SteamLibrary\steamapps\common\Slay the Spire 2\SlayTheSpire2.pck"
OUT_ROOT = os.path.join(WORKSPACE, "private", "artwork")
MANIFEST = "_尺寸清单.csv"

# 与 src/Glutton/Glutton/images/ 对齐：只导出我们真正会用到的那几类。
WANTED_PREFIXES = (
    "images/packed/card_portraits/",   # -> cards/<pool>/<card>.png  (1000x760 大图 / 500x380)
    "images/powers/",                  # -> powers/<slug>.png       (64x64)
    "images/relics/",                  # -> relics/<slug>.png       (128x128 / 256 big)
    "images/ui/combat/",               # -> ui/combat/...
    "images/packed/energy_icons/",     # -> ui/combat/energy_icons/...
)

SKIP_DIRS = ("/beta/",)  # beta 美术与我们无关，跳过以省体积
SKIP_NAMES = ("beta.png", "ancient_beta.png")


def parse_directory(buf: bytes, fsize: int):
    """从缓冲区里重建 pck 目录，返回 [(path, stored_offset, size)]（偏移需 +FILE_BASE）。"""
    anchor = b"localization/eng/cards.json"
    i = buf.rfind(anchor)
    if i < 0:
        raise RuntimeError("找不到目录锚点，缓冲区太小？")
    q0 = i - 4
    entries: list[tuple[str, int, int]] = []

    def read_entry(q: int):
        """返回 (path, stored_offset, size, path_len)，path_len 含 NUL 补齐。"""
        ln = struct.unpack_from("<I", buf, q)[0]
        if not (3 <= ln <= 300) or q + 4 + ln + 36 > len(buf):
            return None
        path = buf[q + 4: q + 4 + ln].rstrip(b"\x00")
        try:
            text = path.decode("utf-8")
        except UnicodeDecodeError:
            return None
        if not text or " " in text or text.startswith("/"):
            return None
        off = struct.unpack_from("<Q", buf, q + 4 + ln)[0]
        size = struct.unpack_from("<Q", buf, q + 4 + ln + 8)[0]
        if off + size > fsize:
            return None
        return text, off, size, ln

    q = q0
    while q + 4 <= len(buf):
        got = read_entry(q)
        if got is None:
            break
        entries.append(got[:3])
        q += 4 + got[3] + 36

    back: list[tuple[str, int, int]] = []
    q = q0
    while q > 0:
        found = None
        for ln in range(5, 301):
            start = q - 36 - 4 - ln
            if start < 0:
                break
            if struct.unpack_from("<I", buf, start)[0] != ln:
                continue
            path = buf[start + 4: start + 4 + ln].rstrip(b"\x00")
            try:
                text = path.decode("utf-8")
            except UnicodeDecodeError:
                continue
            if not text or " " in text or text.startswith("/"):
                continue
            off = struct.unpack_from("<Q", buf, start + 4 + ln)[0]
            size = struct.unpack_from("<Q", buf, start + 4 + ln + 8)[0]
            if off + size > fsize:
                continue
            found = (text, off, size, start)
            break
        if found is None:
            break
        back.append(found[:3])
        q = found[3]
    back.reverse()
    return back + entries


_REMAP = re.compile(r'^path([.][a-z0-9_]+)?="res://(.+?)"', re.M)
_FRONT = 3_000_000
# pck 头 flags=2 表示条目里的 offset 相对 file_base(112)，真实偏移要加回来。
FILE_BASE = 112
# ctex 头 52 字节（magic/version/w/h/flags/...），之后是纹理数据。
CTEX_HEADER = 52


def bucket_of(rel: str) -> str:
    if rel.startswith("cards/"):
        return "cards"
    if rel.startswith("powers/"):
        return "powers"
    if rel.startswith("relics/"):
        return "relics"
    if rel.startswith("ui/"):
        return "ui"
    return "other"


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--write", action="store_true", help="真正写出文件")
    args = ap.parse_args()

    fsize = os.path.getsize(PCK)
    with open(PCK, "rb") as f:
        f.seek(max(0, fsize - _FRONT))
        buf = f.read()
    entries = parse_directory(buf, fsize)
    by_path = {p: (o, s) for p, o, s in entries}
    print(f"目录条目 {len(entries)}")

    # 1) png -> ctex 映射
    remap: dict[str, str] = {}
    source: dict[str, str] = {}
    for path in by_path:
        if not path.startswith(WANTED_PREFIXES) or not path.endswith(".png.import"):
            continue
        if any(d in path for d in SKIP_DIRS) or path.rsplit("/", 1)[-1][:-11] in SKIP_NAMES:
            continue
        off, size = by_path[path]
        with open(PCK, "rb") as f:
            f.seek(off + FILE_BASE)
            text = f.read(size).decode("utf-8", "replace")
        # 同一个 png 常有 s3tc 与 bptc 两个变体：优先 s3tc（BC1/BC3，我们自己能解），
        # 只有 bptc（BC7）时不做像素解码——把 BC7 当 BC3 解出来的是花屏，宁可留尺寸。
        variants = {m.group(1) or "": m.group(2) for m in _REMAP.finditer(text)}
        ctex = variants.get(".s3tc") or variants.get(".bptc") or next(iter(variants.values()), None)
        if ctex:
            remap[path[: -len(".import")]] = ctex
            source[path[: -len(".import")]] = (".s3tc" if variants.get(".s3tc")
                                               else ".bptc" if variants.get(".bptc") else "other")
    kept = sum(1 for v in source.values() if v != ".bptc")
    print(f"待导出 png {len(remap)}（可解码 {kept}，仅 BC7 {len(remap) - kept}）")

    stats: collections.Counter = collections.Counter()
    shapes: collections.Counter = collections.Counter()
    rows: list[tuple[str, int, int, str, str]] = []
    written = 0
    total_bytes = 0

    for png, ctex in sorted(remap.items()):
        rel = png[len("images/"):]
        if rel.startswith("packed/card_portraits/"):
            rel = "cards/" + rel[len("packed/card_portraits/"):]
        elif rel.startswith("packed/energy_icons/"):
            rel = "ui/combat/energy_icons/" + rel[len("packed/energy_icons/"):]
        bucket = bucket_of(rel)

        if ctex not in by_path:
            stats[f"{bucket}: 缺 ctex"] += 1
            continue
        off, size = by_path[ctex]
        with open(PCK, "rb") as f:
            f.seek(off + FILE_BASE)
            data = f.read(size)

        riff = data.find(b"RIFF", 0, 256)
        img = None
        if source.get(png) == ".bptc" and data[:4] == b"GST2":
            # BC7 自己没实现，交给 texture2ddecoder（纯轮子，装不上就只记尺寸）。
            w, h = struct.unpack_from("<II", data, 8)
            if decode_bc7 is None:
                stats[f"{bucket}: 仅 BC7（缺解码库，只记尺寸）"] += 1
                rows.append((rel, w, h, "BC7", ctex))
                continue
            try:
                img = Image.frombytes("RGBA", (w, h), decode_bc7(data[CTEX_HEADER:], w, h))
                stats[f"{bucket}: BC7 解码"] += 1
            except Exception as exc:  # noqa: BLE001
                stats[f"{bucket}: BC7 解码失败 {type(exc).__name__}"] += 1
                rows.append((rel, w, h, "BC7", ctex))
                continue
        elif riff >= 0:
            try:
                webp = Image.open(io.BytesIO(data[riff:]))
                webp.load()
                img = webp
            except Exception as exc:  # noqa: BLE001
                stats[f"{bucket}: WebP 解码失败 {type(exc).__name__}"] += 1
        elif data[:4] == b"GST2":
            w, h = struct.unpack_from("<II", data, 8)
            blocks = max(1, (w + 3) // 4) * max(1, (h + 3) // 4)
            payload = data[CTEX_HEADER:]
            if len(payload) >= blocks * 8 and abs(len(payload) - blocks * 8) < blocks * 4:
                kind = "bc1"
            elif len(payload) >= blocks * 16:
                kind = "bc3"
            else:
                kind = ""
            if kind:
                try:
                    img = decode_bc(payload, w, h, kind)
                    stats[f"{bucket}: {kind.upper()} 解码"] += 1
                except Exception as exc:  # noqa: BLE001
                    stats[f"{bucket}: {kind} 解码失败 {type(exc).__name__}"] += 1
            else:
                stats[f"{bucket}: VRAM 尺寸异常未导出"] += 1
                rows.append((rel, w, h, "VRAM", ctex))
                continue
        else:
            stats[f"{bucket}: 未知格式未导出"] += 1
            continue

        if img is None:
            stats[f"{bucket}: 未导出"] += 1
            continue

        stats[f"{bucket}: 已导出"] += 1
        shapes[f"{bucket} {img.width}x{img.height} {img.mode}"] += 1
        rows.append((rel, img.width, img.height, img.mode, ctex))
        if args.write:
            out = os.path.join(OUT_ROOT, rel.replace("/", os.sep))
            os.makedirs(os.path.dirname(out), exist_ok=True)
            img.save(out, "PNG", optimize=True)
            written += 1
            total_bytes += os.path.getsize(out)

    if args.write:
        os.makedirs(OUT_ROOT, exist_ok=True)
        with open(os.path.join(OUT_ROOT, MANIFEST), "w", encoding="utf-8-sig", newline="") as f:
            w = csv.writer(f)
            w.writerow(["相对路径", "宽", "高", "形态", "来源 ctex"])
            w.writerows(rows)

    print(f"\n{'已写出' if args.write else '可写出'} {written} 张")
    if args.write:
        print(f"总体积 {total_bytes / 1024 / 1024:.1f} MB -> {OUT_ROOT}")
        print(f"尺寸清单 -> {os.path.join(OUT_ROOT, MANIFEST)}（{len(rows)} 行）")
    print("\n分类统计：")
    for k, v in sorted(stats.items()):
        print(f"{v:>6}  {k}")
    print("\n尺寸统计：")
    for k, v in shapes.most_common(24):
        print(f"{v:>6}  {k}")
    return 0


if __name__ == "__main__":
    sys.exit(main())

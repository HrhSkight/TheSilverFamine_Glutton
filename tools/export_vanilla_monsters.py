# -*- coding: utf-8 -*-
"""导出原版所有怪物贴图到 private/artwork/monsters/，供美术参考。

用法：
    python tools/export_vanilla_monsters.py            # 只统计，不写文件
    python tools/export_vanilla_monsters.py --write    # 真正写出

内容：
  1. animations/monsters/<怪物>/ 下每个 *.png.import 对应的 Spine 图集页 → <怪物>/<页名>.png
  2. 每个 *.atlas.import 还原出 atlas 文本 → <怪物>/<atlas名>.atlas.txt
  3. 按 atlas 的 bounds 把图集页切成单个部件 → <怪物>/parts/<atlas名>/<部件名>.png
     （rotate: 90/180/270 的部件会转回正向）
  4. images/monsters 与 images/vfx/monsters 也作为补充导出到 _misc/
  5. _怪物贴图清单.csv、_怪物部件清单.csv 记录尺寸与来源

原理：
  游戏 pck 里没有原始 png，只有 *.png.import 指向的导入产物
  .godot/imported/<原名>.png-<hash>.ctex；普通 ctex 是 GST2 头(52B)+WebP，
  VRAM 版是块压缩（通常是 BC7）。
"""
from __future__ import annotations

import argparse
import collections
import csv
import io
import json
import re
import struct
import sys
from pathlib import Path

from PIL import Image

try:
    from texture2ddecoder import decode_bc7  # type: ignore
except Exception:  # noqa: BLE001
    decode_bc7 = None

WORKSPACE = Path(__file__).resolve().parent.parent
PCK = Path(r"F:\SteamLibrary\steamapps\common\Slay the Spire 2\SlayTheSpire2.pck")
OUT_ROOT = WORKSPACE / "private" / "artwork" / "monsters"
LOC_DIR = WORKSPACE / "_scratch" / "vanilla" / "gamedata"
CTEX_HEADER = 52

_REMAP = re.compile(r'^path(?:\.[a-z0-9_]+)?="res://(.+?)"', re.M)
_ATLAS_DATA = re.compile(r'"atlas_data"\s*:\s*"((?:[^"\\]|\\.)*)"')

# 页面级属性名（用于区分「页名行」和「区域名行」）
_PAGE_KEYS = {"size", "filter", "scale", "format", "pma", "repeat", "dpi"}
_REGION_KEYS = {"bounds", "offsets", "rotate", "index", "split", "pad"}


def read_index() -> tuple[dict[str, tuple[int, int]], int, int]:
    """读取 pck 头与目录，返回 (path -> (offset,size), file_base, dir_off)。"""
    with open(PCK, "rb") as f:
        head = f.read(40)
        if head[:4] != b"GDPC":
            raise SystemExit("不是 Godot pck：" + str(PCK))
        file_base = struct.unpack_from("<Q", head, 24)[0]
        dir_off = struct.unpack_from("<Q", head, 32)[0]
        f.seek(dir_off)
        count = struct.unpack("<I", f.read(4))[0]
        by_path: dict[str, tuple[int, int]] = {}
        for _ in range(count):
            plen = struct.unpack("<I", f.read(4))[0]
            raw = f.read(plen)
            off, size = struct.unpack("<QQ", f.read(16))
            f.read(16 + 4)  # md5 + flags
            name = raw.split(b"\x00")[0].decode("utf-8", "replace")
            by_path[name] = (off, size)
    return by_path, file_base, dir_off


class PckReader:
    def __init__(self) -> None:
        self.by_path, self.file_base, self.dir_off = read_index()
        self._f = open(PCK, "rb")

    def close(self) -> None:
        self._f.close()

    def read(self, path: str) -> bytes:
        off, size = self.by_path[path]
        self._f.seek(self.file_base + off)
        return self._f.read(size)

    def read_text(self, path: str) -> str:
        return self.read(path).decode("utf-8", "replace")


def import_target(text: str) -> str | None:
    """从 .import 文本里取 remap 的 res:// 路径，返回 pck 内路径。"""
    found = _REMAP.findall(text)
    if not found:
        return None
    return found[0]


def decode_ctex(raw: bytes) -> Image.Image | None:
    if raw[:4] != b"GST2":
        return None
    w, h = struct.unpack_from("<II", raw, 8)
    riff = raw.find(b"RIFF", 0, 256)
    if riff >= 0:
        img = Image.open(io.BytesIO(raw[riff:]))
        img.load()
        return img.convert("RGBA")
    if decode_bc7 is None:
        print(f"  ! BC7 解码库缺失，跳过 {w}x{h}")
        return None
    try:
        return Image.frombytes("RGBA", (w, h), decode_bc7(raw[CTEX_HEADER:], w, h))
    except Exception as exc:  # noqa: BLE001
        print(f"  ! 纹理解码失败 {w}x{h}: {exc}")
        return None


def atlas_text(raw: bytes) -> str:
    text = raw.decode("utf-8", "replace")
    if text.lstrip().startswith("{"):
        try:
            obj = json.loads(text)
            for key in ("atlas_data", "data", "atlas"):
                if isinstance(obj.get(key), str):
                    return obj[key]
        except json.JSONDecodeError:
            pass
    m = _ATLAS_DATA.search(text)
    if m:
        try:
            return json.loads('"' + m.group(1) + '"')
        except json.JSONDecodeError:
            pass
    return text


def parse_atlas(text: str) -> list[dict]:
    """解析 Spine atlas 文本 -> [{page, size, regions:[{name,bounds,offsets,rotate}]}]。"""
    lines = [l.strip() for l in text.splitlines()]
    pages: list[dict] = []
    page: dict | None = None
    region: dict | None = None

    def is_page_header(i: int) -> bool:
        if i >= len(lines):
            return False
        line = lines[i]
        if not line.endswith(".png") or ":" in line:
            return False
        j = i + 1
        while j < len(lines) and not lines[j]:
            j += 1
        if j >= len(lines) or ":" not in lines[j]:
            return False
        key = lines[j].split(":", 1)[0].strip()
        return key in _PAGE_KEYS

    i = 0
    while i < len(lines):
        line = lines[i]
        if not line:
            i += 1
            continue
        if is_page_header(i):
            page = {"name": line, "size": None, "regions": []}
            pages.append(page)
            region = None
            i += 1
            continue
        if ":" in line:
            key, value = line.split(":", 1)
            key = key.strip()
            value = value.strip()
            if page is not None:
                if key == "size":
                    try:
                        page["size"] = tuple(int(v) for v in value.split(",")[:2])
                    except ValueError:
                        pass
                elif key == "bounds" and region is not None:
                    try:
                        region["bounds"] = tuple(int(v) for v in value.split(","))
                    except ValueError:
                        pass
                elif key == "offsets" and region is not None:
                    region["offsets"] = value
                elif key == "rotate" and region is not None:
                    region["rotate"] = value
            i += 1
            continue
        # 区域名行
        if page is not None:
            region = {"name": line}
            page["regions"].append(region)
        i += 1
    return pages


def safe_name(name: str) -> str:
    cleaned = re.sub(r'[<>:"/\\|?*\x00-\x1f]', "_", name).strip().strip(".")
    return cleaned or "region"


def parse_rotate(value: str | None) -> int:
    if not value:
        return 0
    v = value.strip().lower()
    if v == "true":
        return 90
    if v == "false":
        return 0
    try:
        return int(float(v)) % 360
    except ValueError:
        return 0


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--write", action="store_true", help="真正写出文件")
    args = ap.parse_args()

    reader = PckReader()
    by_path = reader.by_path
    paths = list(by_path)

    # 中英文名映射
    loc_maps: list[dict[str, str]] = []
    for loc in ("zhs", "eng"):
        fp = LOC_DIR / f"localization__{loc}__monsters.json"
        data = json.loads(fp.read_text(encoding="utf-8-sig")) if fp.exists() else {}
        loc_maps.append({k[:-5]: v for k, v in data.items() if k.endswith(".name")})

    def monster_name(slug: str, names: dict[str, str]) -> str:
        base = slug.upper()
        for cand in (base, base.replace("_", ""), base + "_MONSTER",
                     base.replace("_", "") + "_MONSTER"):
            if cand in names:
                return names[cand]
        for key, value in names.items():
            if key.lower().startswith(base.lower() + "_"):
                return value
        return ""

    monster_files: dict[str, list[str]] = collections.defaultdict(list)
    for p in paths:
        if p.startswith("animations/monsters/"):
            parts = p.split("/")
            if len(parts) >= 3:
                monster_files[parts[2]].append(p)

    page_rows: list[tuple] = []
    part_rows: list[tuple] = []
    stats: collections.Counter = collections.Counter()
    written_pages = written_parts = written_misc = 0
    total_bytes = 0

    for slug in sorted(monster_files):
        files = monster_files[slug]
        outdir = OUT_ROOT / slug
        if args.write:
            outdir.mkdir(parents=True, exist_ok=True)

        # 先解码该怪物所有图集页
        pages_img: dict[str, Image.Image] = {}
        for p in sorted(files):
            if not p.endswith(".png.import"):
                continue
            imp = reader.read_text(p)
            target = import_target(imp)
            if not target or target not in by_path:
                stats["页面: 缺 ctex"] += 1
                continue
            img = decode_ctex(reader.read(target))
            if img is None:
                stats["页面: 解码失败"] += 1
                continue
            page_name = p.rsplit("/", 1)[-1][: -len(".import")]
            pages_img[page_name] = img
            stats["图集页: 已导出"] += 1
            if args.write:
                out = outdir / page_name
                img.save(out, "PNG", optimize=True)
                written_pages += 1
                total_bytes += out.stat().st_size
            page_rows.append((slug, page_name, "atlas_page", img.width, img.height, p))

        # 再解码 atlas 文本并拆分部件
        for p in sorted(files):
            if not p.endswith(".atlas.import"):
                continue
            target = import_target(reader.read_text(p))
            if not target or target not in by_path:
                stats["atlas: 缺 spattlas"] += 1
                continue
            text = atlas_text(reader.read(target))
            atlas_stem = p.rsplit("/", 1)[-1][: -len(".atlas.import")]
            if args.write:
                (outdir / f"{atlas_stem}.atlas.txt").write_text(
                    text, encoding="utf-8", newline="\n")
            pages = parse_atlas(text)
            for page in pages:
                page_name = page["name"]
                img = pages_img.get(page_name)
                if img is None:
                    stats["部件: 缺页图"] += len(page["regions"])
                    continue
                used_names: dict[str, int] = {}
                for region in page["regions"]:
                    rname = region.get("name", "region")
                    bounds = region.get("bounds")
                    if not bounds or len(bounds) != 4:
                        stats["部件: 无 bounds"] += 1
                        continue
                    x, y, w, h = bounds
                    deg = parse_rotate(region.get("rotate"))
                    # Spine 把旋转的区域以逆时针 deg° 存进图集页。
                    # bounds 的 w/h 是旋转前的尺寸；旋转 90/270 时页上的占地是 h×w。
                    if deg in (90, 270):
                        box = (x, y, x + h, y + w)
                    else:
                        box = (x, y, x + w, y + h)
                    if box[0] < 0 or box[1] < 0 or box[2] > img.width or box[3] > img.height:
                        stats["部件: bounds 越界"] += 1
                        continue
                    crop = img.crop(box)
                    if deg:
                        crop = crop.rotate(-deg, expand=True)
                    parts_dir = outdir / "parts" / safe_name(atlas_stem)
                    base = safe_name(rname)
                    count = used_names.get(base, 0) + 1
                    used_names[base] = count
                    fname = f"{base}.png" if count == 1 else f"{base}_{count}.png"
                    part_rel = parts_dir / fname
                    if args.write:
                        parts_dir.mkdir(parents=True, exist_ok=True)
                        crop.save(part_rel, "PNG", optimize=True)
                        written_parts += 1
                        total_bytes += part_rel.stat().st_size
                    stats["部件: 已拆分"] += 1
                    part_rows.append((
                        slug, atlas_stem, page_name, rname,
                        x, y, w, h, deg, region.get("offsets", ""),
                        str(part_rel.relative_to(OUT_ROOT)) if args.write else "",
                    ))

    # 补充：images/monsters 与 images/vfx/monsters
    for prefix, sub in (("images/monsters/", "_misc/images_monsters/"),
                        ("images/vfx/monsters/", "_misc/monster_vfx/")):
        for p in sorted(paths):
            if not p.startswith(prefix) or not p.endswith(".png.import"):
                continue
            target = import_target(reader.read_text(p))
            if not target or target not in by_path:
                stats[f"补充 {sub}: 缺 ctex"] += 1
                continue
            img = decode_ctex(reader.read(target))
            if img is None:
                stats[f"补充 {sub}: 解码失败"] += 1
                continue
            rel = p[len(prefix): -len(".import")]
            out = OUT_ROOT / sub.strip("/") / rel
            if args.write:
                out.parent.mkdir(parents=True, exist_ok=True)
                img.save(out, "PNG", optimize=True)
                written_misc += 1
                total_bytes += out.stat().st_size
            role = "misc_vfx" if "vfx" in prefix else "misc_image"
            page_rows.append(("_misc", rel, role, img.width, img.height, p))
            stats[f"补充 {sub}"] += 1

    if args.write:
        OUT_ROOT.mkdir(parents=True, exist_ok=True)
        with open(OUT_ROOT / "_怪物贴图清单.csv", "w", encoding="utf-8-sig", newline="") as f:
            w = csv.writer(f)
            w.writerow(["怪物目录", "中文名", "英文名", "文件", "类型", "宽", "高", "来源 path"])
            for slug, name, role, width, height, src in page_rows:
                zh = monster_name(slug, loc_maps[0])
                en = monster_name(slug, loc_maps[1])
                w.writerow([slug, zh, en, name, role, width, height, src])
        with open(OUT_ROOT / "_怪物部件清单.csv", "w", encoding="utf-8-sig", newline="") as f:
            w = csv.writer(f)
            w.writerow(["怪物目录", "atlas", "页", "部件名", "x", "y", "w", "h", "rotate", "offsets", "输出文件"])
            w.writerows(part_rows)

    reader.close()
    print(f"怪物目录 {len(monster_files)} 个")
    print(f"{'已写出' if args.write else '可写出'} 图集页 {len([r for r in page_rows if r[2]=='atlas_page'])} 张、"
          f"部件 {len(part_rows)} 个、补充图 {len([r for r in page_rows if r[2].startswith('misc')])} 张")
    if args.write:
        print(f"实际写出 页 {written_pages}、部件 {written_parts}、补充 {written_misc}；总体积 {total_bytes/1024/1024:.1f} MB")
        print(f"输出目录：{OUT_ROOT}")
    print("统计：")
    for k, v in sorted(stats.items()):
        print(f"  {v:>5}  {k}")
    return 0


if __name__ == "__main__":
    sys.exit(main())

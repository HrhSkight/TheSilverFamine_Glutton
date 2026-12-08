# -*- coding: utf-8 -*-
"""把原版 pck 里某个资源（及其依赖）抽取到 private/godot，供 Godot 工程直接打开。

用法：
    python tools/import_vanilla_assets.py images/vfx/fire/basic_fire_noise.png
    python tools/import_vanilla_assets.py --from-scene reference_tscn/creature_visuals_ironclad.tscn

行为：
    - .png → 从同名 .import 找到 ctex，解码（WebP / BC1-BC3 / BC7）后写成 png；
    - .tres/.tscn/.gdshader 等文本资源 → 原样复制；
    - 自动递归解析文本里的 res:// 依赖，直到闭包结束；
    - 统一输出到 private/godot/assets/reference/vanilla/<原相对路径>；
    - 跳过 .cs（本工程没有 C#）。
"""

from __future__ import annotations

import io
import os
import re
import struct
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from bcn import decode_bc  # noqa: E402

PCK = Path(r"F:\SteamLibrary\steamapps\common\Slay the Spire 2\SlayTheSpire2.pck")
OUT = Path("private/godot/assets/reference/vanilla")
RE_REF = re.compile(r'res://([^"\s]+)"')
CTEX_HEADER = 52


class Pck:
    def __init__(self, path: Path):
        self.data = path.read_bytes()
        d = self.data
        if d[:4] != b"GDPC":
            raise SystemExit("不是 Godot pck")
        self.file_base = struct.unpack_from("<Q", d, 24)[0]
        dir_off = struct.unpack_from("<Q", d, 32)[0]
        count = struct.unpack_from("<I", d, dir_off)[0]
        cur = dir_off + 4
        self.index: dict[str, tuple[int, int]] = {}
        for _ in range(count):
            plen = struct.unpack_from("<I", d, cur)[0]
            raw = d[cur + 4: cur + 4 + plen]
            cur += 4 + plen
            off, size = struct.unpack_from("<QQ", d, cur)
            cur += 16 + 16 + 4
            name = raw.split(b"\x00")[0].decode("utf-8", "replace").lstrip("/")
            self.index[name] = (off, size)

    def read(self, name: str) -> bytes | None:
        hit = self.index.get(name)
        if not hit:
            return None
        off, size = hit
        start = self.file_base + off
        return self.data[start: start + size]


def decode_ctex(data: bytes) -> Image.Image:
    w, h = struct.unpack_from("<II", data, 8)
    payload = data[CTEX_HEADER:]
    riff = payload.find(b"RIFF")
    if riff >= 0:
        img = Image.open(io.BytesIO(payload[riff:]))
        img.load()
        return img.convert("RGBA")
    size = len(payload)
    if size >= w * h:  # 16 字节/块 → BC7 或 BC3
        try:
            from texture2ddecoder import decode_bc7  # type: ignore

            return Image.frombytes("RGBA", (w, h), decode_bc7(payload, w, h))
        except ImportError:
            return Image.frombytes("RGBA", (w, h), decode_bc(payload, w, h, "bc3"))
    return Image.frombytes("RGBA", (w, h), decode_bc(payload, w, h, "bc1"))


def import_remap(pck: Pck, png_path: str) -> str | None:
    """png 路径 → ctex 路径（读同名 .import）。"""
    raw = pck.read(png_path + ".import")
    if not raw:
        return None
    text = raw.decode("utf-8", "replace")
    variants: dict[str, str] = {}
    for line in text.splitlines():
        if "=" not in line:
            continue
        key, value = line.split("=", 1)
        if (key == "path" or key.startswith("path.")) and ".ctex" in value:
            variants[key] = value.strip().strip('"')
    for key in (".s3tc", ".bptc", ""):
        if key in variants:
            return variants[key].replace("res://", "")
    return next((v.replace("res://", "") for v in variants.values()), None)


def collect_refs(text: str) -> list[str]:
    return [m for m in RE_REF.findall(text) if not m.endswith(".cs")]


def main() -> int:
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    pck = Pck(PCK)
    seeds: list[str] = []
    if sys.argv[1] == "--from-scene":
        scene = Path(sys.argv[2])
        text = scene.read_text(encoding="utf-8")
        seeds = [s for s in collect_refs(text) if not s.startswith("assets/")]
    else:
        seeds = [sys.argv[1]]

    seen: set[str] = set()
    queue = list(seeds)
    ok = fail = 0
    while queue:
        rel = queue.pop()
        if rel in seen or rel.endswith(".cs") or rel.endswith(".uid"):
            continue
        seen.add(rel)

        if rel.endswith(".png"):
            raw = pck.read(rel)
            if raw and raw[:4] == b"GST2":  # 没有 .import，pck 里直接存的是 ctex
                img = decode_ctex(raw)
                dst = OUT / rel
                dst.parent.mkdir(parents=True, exist_ok=True)
                img.save(dst)
                ok += 1
                continue
            ctex = import_remap(pck, rel)
            if not ctex:
                print(f"[跳过] {rel}: 无 .import 映射")
                fail += 1
                continue
            raw = pck.read(ctex)
            if not raw:
                print(f"[跳过] {rel}: pck 里没有 {ctex}")
                fail += 1
                continue
            img = decode_ctex(raw)
            dst = OUT / rel
            dst.parent.mkdir(parents=True, exist_ok=True)
            img.save(dst)
            ok += 1
            continue

        raw = pck.read(rel)
        if not raw:
            print(f"[跳过] {rel}: pck 里没有该文件")
            fail += 1
            continue
        dst = OUT / rel
        dst.parent.mkdir(parents=True, exist_ok=True)
        dst.write_bytes(raw)
        ok += 1
        if rel.endswith((".tres", ".tscn", ".gdshader", ".material")):
            queue.extend(collect_refs(raw.decode("utf-8", "replace")))

    print(f"导入完成：成功 {ok}，失败 {fail}，输出目录 {OUT}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

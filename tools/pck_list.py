# -*- coding: utf-8 -*-
"""列出 / 解包 Godot 4.5 的 .pck（GDPC version 3）。

用法：
    python tools/pck_list.py <pck>                    # 扩展名分布 + 前 300 条
    python tools/pck_list.py <pck> --grep spine        # 路径含关键字的条目
    python tools/pck_list.py <pck> --extract <目录>    # 解包到目录

实测头布局（本作与各 mod 的 pck 一致）：
    "GDPC"(0) ver=3(4) major(8) minor(12) patch(16) flags(20)
    file_base@24(u64)  dir_offset@32(u64)  reserved...
条目录：count(u32) 之后每条 = path_len(u32) path(含 NUL 填充) offset(u64) size(u64) md5(16) flags(u32)
真实文件位置 = file_base + offset。
"""
import collections
import struct
import sys
from pathlib import Path

PADDING = b"\x00"


def parse(path):
    data = Path(path).read_bytes()
    if data[:4] != b"GDPC":
        raise SystemExit("不是 Godot pck：" + str(path))
    version = struct.unpack_from("<I", data, 4)[0]
    file_base = struct.unpack_from("<Q", data, 24)[0]
    dir_off = struct.unpack_from("<Q", data, 32)[0]
    if not (0 < dir_off < len(data) - 8):
        raise SystemExit(f"dir_offset 异常：{dir_off}")

    count = struct.unpack_from("<I", data, dir_off)[0]
    cur = dir_off + 4
    entries = []
    for _ in range(count):
        plen = struct.unpack_from("<I", data, cur)[0]
        raw = data[cur + 4:cur + 4 + plen]
        cur += 4 + plen
        off, size = struct.unpack_from("<QQ", data, cur)
        cur += 16 + 16 + 4
        name = raw.split(b"\x00")[0].decode("utf-8", "replace")
        entries.append((name, off, size))
    return dict(version=version, file_base=file_base, dir_pos=dir_off, entries=entries)


def main(argv):
    if len(argv) < 2:
        raise SystemExit(__doc__)
    info = parse(argv[1])
    entries = info["entries"]
    grep = extract = None
    i = 2
    while i < len(argv):
        if argv[i] == "--grep":
            grep = argv[i + 1].lower()
            i += 2
        elif argv[i] == "--extract":
            extract = Path(argv[i + 1])
            i += 2
        else:
            i += 1

    shown = [e for e in entries if not grep or grep in e[0].lower()]
    print(f"pck v{info['version']} 条目 {len(entries)}（file_base={info['file_base']}, dir@{info['dir_pos']}）")
    if grep:
        print(f"含 '{grep}' 的条目 {len(shown)}：")
        for name, off, size in shown[:400]:
            print(f"  {size:>9}  {name}")
    else:
        c = collections.Counter(
            e[0].rsplit(".", 1)[-1].lower() if "." in e[0] else "(无扩展名)" for e in entries)
        print("扩展名分布：", ", ".join(f".{k}×{v}" for k, v in c.most_common(20)))
        for name, off, size in shown[:300]:
            print(f"  {size:>9}  {name}")

    if extract:
        data = Path(argv[1]).read_bytes()
        base = info["file_base"]
        extract.mkdir(parents=True, exist_ok=True)
        for name, off, size in entries:
            out = extract / name
            out.parent.mkdir(parents=True, exist_ok=True)
            out.write_bytes(data[base + off: base + off + size])
        print(f"已解包 {len(entries)} 个文件到 {extract}")


if __name__ == "__main__":
    main(sys.argv)

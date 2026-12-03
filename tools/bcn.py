# -*- coding: utf-8 -*-
"""最小可用的 BC1/BC2/BC3 解码器（Godot 的 .s3tc.ctex 就是这类块压缩数据）。

只依赖 numpy + Pillow。用法：
    img = decode_bc(data, width, height, kind)   # kind ∈ {"bc1","bc2","bc3"}
"""

from __future__ import annotations

import struct

import numpy as np
from PIL import Image


def _rgb565(c: int) -> tuple[int, int, int]:
    r = (c >> 11) & 0x1F
    g = (c >> 5) & 0x3F
    b = c & 0x1F
    return (r << 3) | (r >> 2), (g << 2) | (g >> 4), (b << 3) | (b >> 2)


def _color_palette(c0: int, c1: int) -> list[tuple[int, int, int]]:
    a, b = _rgb565(c0), _rgb565(c1)
    if c0 > c1:
        return [a, b,
                tuple((2 * x + y) // 3 for x, y in zip(a, b)),
                tuple((x + 2 * y) // 3 for x, y in zip(a, b))]
    return [a, b,
            tuple((x + y) // 2 for x, y in zip(a, b)),
            (0, 0, 0)]


def _alpha_palette(a0: int, a1: int) -> list[int]:
    if a0 > a1:
        return [a0, a1] + [((7 - i) * a0 + i * a1) // 7 for i in range(1, 7)]
    return [a0, a1] + [((5 - i) * a0 + i * a1) // 5 for i in range(1, 5)] + [0, 255]


def decode_bc(data: bytes, width: int, height: int, kind: str) -> Image.Image:
    bw, bh = (width + 3) // 4, (height + 3) // 4
    stride = 8 if kind == "bc1" else 16
    out = np.zeros((bh * 4, bw * 4, 4), dtype=np.uint8)
    need = bw * bh * stride
    if len(data) < need:
        raise ValueError(f"数据不足：需要 {need}，实际 {len(data)}")

    for by in range(bh):
        for bx in range(bw):
            o = (by * bw + bx) * stride
            blk = data[o:o + stride]
            if kind == "bc1":
                alpha = None
                c0, c1 = struct.unpack_from("<HH", blk, 0)
                cbits = int.from_bytes(blk[4:8], "little")
            else:
                if kind == "bc2":
                    a = int.from_bytes(blk[0:8], "little")
                    alpha = [((a >> (4 * i)) & 0xF) * 17 for i in range(16)]
                else:
                    a0, a1 = blk[0], blk[1]
                    pal = _alpha_palette(a0, a1)
                    abits = int.from_bytes(blk[2:8], "little")
                    alpha = [pal[(abits >> (3 * i)) & 7] for i in range(16)]
                c0, c1 = struct.unpack_from("<HH", blk, 8)
                cbits = int.from_bytes(blk[12:16], "little")
            cp = _color_palette(c0, c1)
            for i in range(16):
                c = cp[(cbits >> (2 * i)) & 3]
                al = 255 if alpha is None else alpha[i]
                out[by * 4 + i // 4, bx * 4 + i % 4] = (c[0], c[1], c[2], al)
    return Image.fromarray(out[:height, :width], "RGBA")

"""把作者的 glutton_energy_icon.png 拆成能量计数器需要的 5 层贴图（256x256 RGBA）。

BaseLib 的 NEnergyCounterFactory.FromLegacy 会把这 5 层叠起来，其中第 2/3 层在
%RotationLayers 下按 30°/s、60°/s 旋转（energy>0 时），所以动态完全由这两层承担。

层分工：
  1 orb.png    球体本体（静态，按新版尺寸放大到 220/256）
  2 sheen.png  旋转的新月形扫光（30°/s）
  3 ring.png   旋转的 3 颗能量粒子 + 外缘微光（60°/s，与扫光产生视差）
  4 halo.png   静态外发光（让球看起来更大、更有体积）
  5 rim.png    静态左上轮廓高光（固定光源，不旋转）

用法：python tools/gen_energy_orb_layers.py
"""
from __future__ import annotations

import math
import os

import numpy as np
from PIL import Image

SRC = "src/Glutton/Glutton/images/ui/combat/glutton_energy_icon.png"
OUT = "src/Glutton/Glutton/images/ui/combat"

SIZE = 256
ORB = 220  # 球体在 256 画布上的直径（原版 layer1 是 72%，这里放大到 86%）
C_GOLD = np.array([232, 238, 248], dtype=np.float32)
C_WARM = np.array([255, 255, 255], dtype=np.float32)


def canvas() -> np.ndarray:
    return np.zeros((SIZE, SIZE, 4), dtype=np.float32)


def grid() -> tuple[np.ndarray, np.ndarray, np.ndarray]:
    ys, xs = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32)
    cx = cy = (SIZE - 1) / 2
    dx, dy = xs - cx, ys - cy
    r = np.hypot(dx, dy) / (ORB / 2)  # 以球半径为 1
    theta = np.arctan2(dy, dx)
    return r, theta, np.hypot(dx, dy)


def band(r: np.ndarray, lo: float, hi: float, soft: float = 0.06) -> np.ndarray:
    """r 落在 [lo, hi] 之间的软边遮罩。"""
    inner = np.clip((r - lo) / soft, 0, 1)
    outer = np.clip((hi - r) / soft, 0, 1)
    return np.minimum(inner, outer)


def paint(alpha: np.ndarray, color: np.ndarray) -> np.ndarray:
    rgba = canvas()
    rgba[..., :3] = color
    rgba[..., 3] = np.clip(alpha, 0, 255)
    return rgba


def save(rgba: np.ndarray, name: str) -> None:
    path = os.path.join(OUT, name)
    Image.fromarray(rgba.round().astype(np.uint8), "RGBA").save(path, "PNG", optimize=True)
    print(f"{name:28s} {Image.open(path).size} {os.path.getsize(path)} B")


def main() -> None:
    art = Image.open(SRC).convert("RGBA")
    art = art.crop(art.getbbox()).resize((ORB, ORB), Image.LANCZOS)

    r, theta, rad = grid()

    # 1) 球体本体：居中摆放，不做任何加工（作者的画就是主体）
    base = canvas()
    o = (SIZE - ORB) // 2
    base[o:o + ORB, o:o + ORB] = np.asarray(art, dtype=np.float32)
    save(base, "glutton_energy_orb.png")

    # 2) 旋转扫光：球面上的一条新月形亮带，转起来像有光源在扫过金属球
    lobe = np.maximum(0.0, np.cos(theta - math.radians(-35))) ** 3
    crescent = np.maximum(0.0, np.cos(theta - math.radians(-35))) ** 8
    sheen = (lobe * 0.45 + crescent * 0.9) * band(r, 0.05, 0.90, 0.14) * 104
    save(paint(sheen, C_WARM), "glutton_orb_sheen.png")

    # 3) 旋转流光：3 颗贴着球外缘的"能量粒子"（60°/s），比扫光快一倍 → 两层产生视差
    motes = np.zeros_like(r)
    for k in range(3):
        ang = theta - math.radians(k * 120)
        along = np.maximum(0.0, np.cos(ang)) ** 10
        motes += along * np.exp(-((r - 1.05) ** 2) / (2 * 0.055 ** 2))
    trace = np.maximum(0.0, np.cos(3 * theta)) ** 6 * band(r, 0.99, 1.02, 0.03) * 0.35
    save(paint((motes * 150 + trace * 60), C_GOLD), "glutton_orb_ring.png")

    # 4) 静态外发光：球外一圈柔光，撑大视觉体积
    halo = np.exp(-((rad - ORB * 0.47) ** 2) / (2 * (ORB * 0.10) ** 2))
    halo *= np.clip((SIZE / 2 - rad) / 6.0, 0, 1)
    save(paint(halo * 72, C_GOLD), "glutton_orb_halo.png")

    # 5) 静态左上轮廓高光：固定光位，给球体体积感
    rim_lobe = np.maximum(0.0, np.cos(theta - math.radians(-135))) ** 2
    rim = rim_lobe * band(r, 0.88, 1.0, 0.05) * 110
    save(paint(rim, C_WARM), "glutton_orb_rim.png")


if __name__ == "__main__":
    main()

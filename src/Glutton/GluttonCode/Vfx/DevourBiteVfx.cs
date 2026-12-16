using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Combat;

namespace Glutton.Vfx;

/// <summary>
/// 「吞食」专用消耗演出（v0.5.4.14 重做）：五段式——**吸入 → 试探轻咬 → 蓄力巨咬 → 碎裂 → 收缩吞咽**。
///
/// 造型口径（用户 m13546）：牙齿沿**椭圆口腔**环状排列、长短歪斜不一（粗犷），**不要牙床**。
/// 每颗牙沿椭圆弧取切线与内法线生成：牙根落在弧上、牙尖朝口腔中心，
/// 长度/宽度/歪斜由固定种子伪随机给出——同一张卡每次形状一致（不闪），整体不规则。
///
/// 实现方式（2026-12-09 修正）：**自建舞台**，不依赖原版消耗 VFX 节点。
/// 早先的 Harmony 拦截挂在 <c>NCardExhaustVfx</c> 上，而手牌消耗实际走的是
/// <c>NCardExhaustQuickVfx</c>，所以一次都没触发（见 private/collab 的探伤回执）。
/// 现在由 <c>GluttonFeed.ActivelyConsume</c> 在 <c>CardCmd.Exhaust</c> 之前主动调用本类，
/// 舞台挂在战斗 UI 层、按**卡牌全局坐标**定位，与引擎的坐标空间解耦。
///
/// v0.5.4.14：从"一条 Tween 单拍咬合"升级成逐帧编排的 <see cref="DevourBiteStage"/>：
/// 口腔自转吸入（气流拖尾 + 旋涡弧）→ 一口轻咬（小震动/小闪白）→ 蓄力把嘴张到最大 →
/// 巨咬（大口闪白、冲击环、碎屑飞溅、火花、震屏）→ 闭口旋转收缩"吞下"。
/// 全部程序生成：零贴图、零 <c>.import</c> 资源依赖；still fire-and-forget，不阻塞逻辑。
/// </summary>
public static class DevourBiteVfx
{
    /// <summary>牙齿主体：冷银白（v0.5.5.1 反馈：银白色主色）。</summary>
    internal static readonly Color ToothColor = new("F7FBFF");

    /// <summary>口腔内沿：银灰，替代"牙床"，只勾一条边。</summary>
    internal static readonly Color RimColor = new("5E6B7D");

    /// <summary>口腔深处：银蓝灰（抛弃原暗紫底色）。</summary>
    internal static readonly Color ThroatColor = new("8FA1B6");

    /// <summary>吸入气流/旋涡的颜色：冷银白。</summary>
    internal static readonly Color StreakColor = new("EAF6FF");

    /// <summary>冲击环：银白。</summary>
    internal static readonly Color RingColor = new("D8E6F7");

    /// <summary>咬合闪白：纯白。</summary>
    internal static readonly Color FlashColor = new("FFFFFF");

    /// <summary>咬合瞬间的喉内余光：银白亮光。</summary>
    internal static readonly Color EmberColor = new("E4F0FF");

    /// <summary>飞溅碎屑的银灰色。</summary>
    internal static readonly Color DebrisSilver = new("A9B8CB");

    /// <summary>飞溅碎屑的亮银色。</summary>
    internal static readonly Color DebrisLight = new("E3ECF7");

    /// <summary>整段演出时长（毫秒）。调用方只做表现层提示，不据此阻塞逻辑。</summary>
    public const int DurationMs = 1000;

    /// <summary>同时存在的咬合舞台上限（探伤 2026-12-14：防止任何调用方失控时把节点堆爆）。</summary>
    private const int MaxConcurrentStages = 8;

    /// <summary>
    /// 在 <paramref name="ui"/> 层上、以 <paramref name="globalCenter"/> 为中心播一次吞食演出。
    /// 位置参数一律用**全局坐标**，内部换算到舞台局部，避免父子坐标系错位。
    /// </summary>
    public static void PlayAt(CanvasItem? ui, Vector2 globalCenter, Vector2 cardSize)
    {
        if (ui == null || !GodotObject.IsInstanceValid(ui))
        {
            return;
        }

        // 战斗已结束（胜利/失败结算中）：不再新建舞台（探伤 2026-12-14「放任死循环卡死」）。
        if (CombatManager.Instance.IsOverOrEnding)
        {
            return;
        }

        // 同时存在的舞台设上限：正常一次吞食最多 1~几张牌，8 个足够；未来调用方失控也不会把节点堆爆。
        int active = 0;
        foreach (var child in ui.GetChildren())
        {
            if (child is DevourBiteStage stage && GodotObject.IsInstanceValid(stage) && !stage.IsQueuedForDeletion())
            {
                active++;
            }
        }
        if (active >= MaxConcurrentStages)
        {
            return;
        }

        var host = new DevourBiteStage
        {
            Name = "GluttonBite",
            ZIndex = 512,
        };
        host.Setup(cardSize);
        ui.AddChild(host);
        host.GlobalPosition = globalCenter;
    }
}

/// <summary>
/// 吞食演出的舞台：所有几何（牙、口腔、环、碎屑）都在 <see cref="_Draw"/> 里按时间逐帧画，
/// 不用 Tween —— 这样多段节奏、震屏、闪白、粒子能精确叠在一起，也不会和引擎的 Tween 打架。
/// </summary>
internal sealed partial class DevourBiteStage : Node2D
{
    // ---- 时间轴（秒）------------------------------------------------------------------
    private const float TSuctionEnd = 0.22f;      // 吸入结束
    private const float TChomp1End = 0.31f;       // 第一口轻咬完成
    private const float TChomp2Snap = 0.40f;      // 巨咬开始咬下
    private const float TChomp2End = 0.46f;       // 巨咬完成
    private const float TSwallowEnd = 0.78f;      // 收缩吞咽结束
    private const float TEnd = 1.0f;              // 余韵结束、自毁

    private struct Tooth
    {
        public Vector2[] Pts;
        public Color Color;
    }

    private sealed class JawData
    {
        public Vector2[] Rim = Array.Empty<Vector2>();
        public Tooth[] Teeth = Array.Empty<Tooth>();
    }

    private struct Streak
    {
        public float Angle;
        public float Phase;
        public float Width;
    }

    private struct Bit
    {
        public Vector2 Spawn;
        public Vector2 Velocity;
        public float Gravity;
        public float Spin;
        public float Size;
        public Color Color;
    }

    private JawData _topJaw = null!;
    private JawData _bottomJaw = null!;
    private Streak[] _streaks = Array.Empty<Streak>();
    private Bit[] _bits = Array.Empty<Bit>();

    private float _a, _b, _rx, _ry, _r;
    private float _t;
    private Vector2 _shake;
    private bool _whoosh, _snd1, _snd2, _gulp;

    /// <summary>构建几何数据。必须在加入场景树之前调用。</summary>
    public void Setup(Vector2 cardSize)
    {
        var w = Mathf.Max(cardSize.X, 1f);
        var h = Mathf.Max(cardSize.Y, 1f);
        _a = Mathf.Max(w * 0.62f, 48f);
        _b = Mathf.Max(h * 0.58f, 48f);
        _rx = Mathf.Max(w * 0.74f, 40f);
        _ry = Mathf.Max(h * 0.72f, 40f);
        _r = Mathf.Min(_a, _b);

        _topJaw = BuildJaw(_a, _b, top: true, seed: 20261209);
        _bottomJaw = BuildJaw(_a, _b, top: false, seed: 77132);

        var rng = new Random(90210);

        _streaks = new Streak[16];
        for (var i = 0; i < _streaks.Length; i++)
        {
            _streaks[i] = new Streak
            {
                Angle = i * Mathf.Tau / _streaks.Length + (float)(rng.NextDouble() - 0.5) * 0.4f,
                Phase = (float)rng.NextDouble(),
                Width = 1.6f + (float)rng.NextDouble() * 2.6f,
            };
        }

        _bits = new Bit[14];
        for (var i = 0; i < _bits.Length; i++)
        {
            var ang = i * Mathf.Tau / _bits.Length + (float)(rng.NextDouble() - 0.5) * 0.5f;
            var speed = _r * (1.2f + 1.7f * (float)rng.NextDouble());
            var pick = rng.NextDouble();
            _bits[i] = new Bit
            {
                Spawn = new Vector2(Mathf.Cos(ang) * _a * 0.8f, Mathf.Sin(ang) * _b * 0.7f),
                Velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * speed,
                Gravity = _r * (4f + 3f * (float)rng.NextDouble()),
                Spin = ((float)rng.NextDouble() - 0.5f) * 18f,
                Size = _r * (0.03f + 0.04f * (float)rng.NextDouble()),
                Color = pick < 0.6 ? DevourBiteVfx.ToothColor : (pick < 0.85 ? DevourBiteVfx.DebrisSilver : DevourBiteVfx.DebrisLight),
            };
        }
    }

    public override void _Process(double delta)
    {
        _t += (float)delta;

        // 音效与画面同源时间轴（都用 _t，避免 Tween 延迟误差）。
        if (!_whoosh && _t >= 0.02f)
        {
            _whoosh = true;
            BiteSound.PlayWhoosh(this);
        }

        if (!_snd1 && _t >= TChomp1End - 0.015f)
        {
            _snd1 = true;
            BiteSound.Play(this, 1.16f, -4f);
        }

        if (!_snd2 && _t >= TChomp2End - 0.015f)
        {
            _snd2 = true;
            BiteSound.Play(this, 0.88f, -1f);
        }

        if (!_gulp && _t >= 0.58f)
        {
            _gulp = true;
            BiteSound.PlayGulp(this);
        }

        if (_t >= TEnd)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        var t = _t;
        if (t > TEnd + 0.01f)
        {
            return;
        }

        _shake = ShakeAt(t);
        var s = ScaleAt(t);
        var rot = RotAt(t);
        var gap = GapAt(t);
        var throatAlpha = ThroatAlphaAt(t);
        var jawAlpha = JawAlphaAt(t);

        DrawRings(t);
        DrawVortex(t);
        DrawStreaks(t);
        DrawThroat(s, rot, throatAlpha);
        DrawEmber(t, s, rot);

        if (jawAlpha > 0.001f && s > 0.02f)
        {
            DrawJaw(_topJaw, new Vector2(0f, -gap * _b), s, rot, jawAlpha);
            DrawJaw(_bottomJaw, new Vector2(0f, gap * _b), s, rot, jawAlpha);
        }

        DrawBits(t);
        DrawSparks(t);
        DrawFlash(t);
    }

    // ---- 时间轴取值 -------------------------------------------------------------------

    private static float ScaleAt(float t)
    {
        if (t < TSuctionEnd)
        {
            return Mathf.Lerp(0.50f, 1f, EaseOutBack(t / TSuctionEnd));
        }

        if (t < TChomp2End)
        {
            return 1f;
        }

        if (t < TSwallowEnd)
        {
            var q = (t - TChomp2End) / (TSwallowEnd - TChomp2End);
            return Mathf.Lerp(1f, 0.04f, EaseInCubic(q));
        }

        return 0.04f;
    }

    private static float RotAt(float t)
    {
        if (t < TSuctionEnd)
        {
            return Mathf.Lerp(-0.13f, 0f, EaseOutCubic(t / TSuctionEnd));
        }

        if (t >= TChomp2End && t < TSwallowEnd)
        {
            var q = (t - TChomp2End) / (TSwallowEnd - TChomp2End);
            return q * q * 0.55f;
        }

        return 0f;
    }

    /// <summary>上下牙各自离中心的高度（以 _b 为单位；负值表示咬过头）。</summary>
    private static float GapAt(float t)
    {
        if (t < TSuctionEnd)
        {
            return Mathf.Lerp(1.05f, 0.34f, EaseOutCubic(t / TSuctionEnd));
        }

        if (t < 0.26f)
        {
            return Mathf.Lerp(0.34f, 0.42f, EaseOutQuad((t - TSuctionEnd) / 0.04f));
        }

        if (t < TChomp1End)
        {
            return Mathf.Lerp(0.42f, 0.02f, EaseInCubic((t - 0.26f) / 0.05f));
        }

        if (t < TChomp2Snap)
        {
            return Mathf.Lerp(0.02f, 0.55f, EaseOutCubic((t - TChomp1End) / (TChomp2Snap - TChomp1End)));
        }

        if (t < TChomp2End)
        {
            return Mathf.Lerp(0.55f, -0.02f, EaseInCubic((t - TChomp2Snap) / (TChomp2End - TChomp2Snap)));
        }

        return -0.02f;
    }

    private static float ThroatAlphaAt(float t)
    {
        if (t < TSuctionEnd)
        {
            return EaseOutQuad(t / TSuctionEnd) * 0.88f;
        }

        if (t < TChomp2End)
        {
            return 0.88f;
        }

        if (t < TSwallowEnd)
        {
            var q = (t - TChomp2End) / (TSwallowEnd - TChomp2End);
            return 0.88f * (1f - EaseInQuad(Clamp01((q - 0.45f) / 0.55f)));
        }

        return 0f;
    }

    private static float JawAlphaAt(float t)
    {
        if (t < TSuctionEnd)
        {
            return Clamp01(t / (TSuctionEnd * 0.55f));
        }

        if (t < TChomp2End)
        {
            return 1f;
        }

        if (t < TSwallowEnd)
        {
            var q = (t - TChomp2End) / (TSwallowEnd - TChomp2End);
            return 1f - EaseInQuad(Clamp01((q - 0.62f) / 0.38f));
        }

        return 0f;
    }

    private static Vector2 ShakeAt(float t)
    {
        var amp = 0f;
        if (t >= TChomp1End)
        {
            var x = (t - TChomp1End) / 0.10f;
            if (x < 1f)
            {
                amp += 4f * (1f - x) * (1f - x);
            }
        }

        if (t >= TChomp2End)
        {
            var x = (t - TChomp2End) / 0.22f;
            if (x < 1f)
            {
                amp += 11f * (1f - x) * (1f - x);
            }
        }

        if (amp <= 0.001f)
        {
            return Vector2.Zero;
        }

        return new Vector2(amp * Mathf.Sin(t * 137f), amp * 0.6f * Mathf.Cos(t * 103f));
    }

    // ---- 各图层 ---------------------------------------------------------------------

    private void DrawRings(float t)
    {
        DrawRing(t, TChomp1End, 0.18f, 0.35f, 1.30f, 0.65f);
        DrawRing(t, TChomp2End, 0.32f, 0.50f, 2.00f, 0.95f);
        DrawRing(t, TChomp2End + 0.06f, 0.28f, 0.30f, 1.55f, 0.55f);
        DrawRing(t, TSwallowEnd - 0.05f, 0.20f, 0.10f, 0.65f, 0.60f);
    }

    private void DrawRing(float t, float t0, float dur, float from, float to, float alpha)
    {
        var x = (t - t0) / dur;
        if (x < 0f || x >= 1f)
        {
            return;
        }

        var rr = Mathf.Lerp(from, to, EaseOutCubic(x));
        var thick = Mathf.Lerp(0.14f, 0.02f, x) * _a;
        var a = alpha * (1f - x) * (1f - x);
        DrawEllipseRing(_a * rr, _b * rr, thick, a);
    }

    private void DrawEllipseRing(float rx, float ry, float thickness, float alpha)
    {
        const int seg = 56;
        var hx = rx + thickness * 0.5f;
        var hy = ry + thickness * 0.5f;
        var ix = Mathf.Max(rx - thickness * 0.5f, 0.5f);
        var iy = Mathf.Max(ry - thickness * 0.5f, 0.5f);

        var outer = new Vector2[seg];
        var inner = new Vector2[seg];
        for (var i = 0; i < seg; i++)
        {
            var ang = Mathf.Tau * i / seg;
            var c = Mathf.Cos(ang);
            var sn = Mathf.Sin(ang);
            outer[i] = new Vector2(c * hx, sn * hy) + _shake;
            inner[i] = new Vector2(c * ix, sn * iy) + _shake;
        }

        var poly = new Vector2[seg * 2];
        Array.Copy(outer, 0, poly, 0, seg);
        for (var i = 0; i < seg; i++)
        {
            poly[seg + i] = inner[seg - 1 - i];
        }

        DrawColoredPolygon(poly, new Color(DevourBiteVfx.RingColor.R, DevourBiteVfx.RingColor.G, DevourBiteVfx.RingColor.B, alpha));
    }

    /// <summary>吸入阶段的旋涡弧：三条绕口腔外缘旋转的弧线。</summary>
    private void DrawVortex(float t)
    {
        const float phaseEnd = 0.34f;
        if (t >= phaseEnd)
        {
            return;
        }

        var p = t / phaseEnd;
        const int arcs = 3;
        const int seg = 18;
        for (var k = 0; k < arcs; k++)
        {
            var start = p * 3.2f + k * 2.094f;
            var pts = new Vector2[seg];
            for (var i = 0; i < seg; i++)
            {
                var u = i / (float)(seg - 1);
                var ang = start + u * 0.85f;
                pts[i] = new Vector2(Mathf.Cos(ang) * _a * 1.22f, Mathf.Sin(ang) * _b * 1.22f) + _shake;
            }

            var alpha = 0.55f * (1f - p);
            DrawPolyline(pts, new Color(DevourBiteVfx.StreakColor.R, DevourBiteVfx.StreakColor.G, DevourBiteVfx.StreakColor.B, alpha), 3.0f, true);
        }
    }

    /// <summary>吸入阶段被吸向口腔中心的直线气流。</summary>
    private void DrawStreaks(float t)
    {
        const float phaseEnd = 0.36f;
        if (t >= phaseEnd)
        {
            return;
        }

        var p = t / phaseEnd;
        for (var i = 0; i < _streaks.Length; i++)
        {
            var st = _streaks[i];
            var phase = Frac(p * 1.6f + st.Phase);
            var alpha = Mathf.Sin(Mathf.Pi * phase) * 0.55f * (1f - p * 0.8f);
            if (alpha <= 0.01f)
            {
                continue;
            }

            var r0 = Mathf.Lerp(1.75f, 0.35f, phase);
            var r1 = r0 * 0.80f;
            var c = Mathf.Cos(st.Angle);
            var sn = Mathf.Sin(st.Angle);
            var p0 = new Vector2(c * _a * r0, sn * _b * r0) + _shake;
            var p1 = new Vector2(c * _a * r1, sn * _b * r1) + _shake;
            DrawLine(p0, p1, new Color(DevourBiteVfx.StreakColor.R, DevourBiteVfx.StreakColor.G, DevourBiteVfx.StreakColor.B, alpha),
                st.Width * (0.4f + 0.6f * (1f - p)), true);
        }
    }

    private void DrawThroat(float s, float rot, float alpha)
    {
        if (alpha <= 0.001f || s <= 0.02f)
        {
            return;
        }

        const int seg = 56;
        var poly = new Vector2[seg];
        for (var i = 0; i < seg; i++)
        {
            var ang = Mathf.Tau * i / seg;
            poly[i] = MouthPoint(new Vector2(Mathf.Cos(ang) * _rx, Mathf.Sin(ang) * _ry), s, rot);
        }

        DrawColoredPolygon(poly, new Color(DevourBiteVfx.ThroatColor.R, DevourBiteVfx.ThroatColor.G, DevourBiteVfx.ThroatColor.B, alpha));
    }

    /// <summary>咬合瞬间喉内的银白余晖。</summary>
    private void DrawEmber(float t, float s, float rot)
    {
        var alpha = Pulse(t, TChomp1End, 0.14f, 0.30f) + Pulse(t, TChomp2End, 0.22f, 0.45f);
        if (alpha <= 0.01f || s <= 0.02f)
        {
            return;
        }

        const int seg = 40;
        var poly = new Vector2[seg];
        for (var i = 0; i < seg; i++)
        {
            var ang = Mathf.Tau * i / seg;
            poly[i] = MouthPoint(new Vector2(Mathf.Cos(ang) * _rx * 0.92f, Mathf.Sin(ang) * _ry * 0.86f), s, rot);
        }

        DrawColoredPolygon(poly, new Color(DevourBiteVfx.EmberColor.R, DevourBiteVfx.EmberColor.G, DevourBiteVfx.EmberColor.B, alpha));
    }

    private void DrawJaw(JawData jaw, Vector2 jawOffset, float s, float rot, float alpha)
    {
        var rim = new Vector2[jaw.Rim.Length];
        for (var i = 0; i < rim.Length; i++)
        {
            rim[i] = MouthPoint(jaw.Rim[i] + jawOffset, s, rot);
        }

        DrawColoredPolygon(rim, new Color(DevourBiteVfx.RimColor.R, DevourBiteVfx.RimColor.G, DevourBiteVfx.RimColor.B, alpha));

        for (var k = 0; k < jaw.Teeth.Length; k++)
        {
            var tooth = jaw.Teeth[k];
            var pts = new Vector2[tooth.Pts.Length];
            for (var i = 0; i < pts.Length; i++)
            {
                pts[i] = MouthPoint(tooth.Pts[i] + jawOffset, s, rot);
            }

            DrawColoredPolygon(pts, new Color(tooth.Color.R, tooth.Color.G, tooth.Color.B, alpha));
        }
    }

    private Vector2 MouthPoint(Vector2 p, float s, float rot)
    {
        return p.Rotated(rot) * s + _shake;
    }

    /// <summary>巨咬后飞溅的碎屑（带重力与自转）。</summary>
    private void DrawBits(float t)
    {
        var dt = t - TChomp2End;
        if (dt < 0f || dt > 0.55f)
        {
            return;
        }

        var alpha = 1f - Clamp01((dt - 0.32f) / 0.22f);
        if (alpha <= 0.01f)
        {
            return;
        }

        for (var i = 0; i < _bits.Length; i++)
        {
            var bit = _bits[i];
            var pos = bit.Spawn + bit.Velocity * dt + new Vector2(0f, bit.Gravity * dt * dt * 0.5f) + _shake;
            var size = bit.Size * (1f - 0.35f * Clamp01(dt / 0.55f));
            var ang = bit.Spin * dt;

            var poly = new Vector2[4];
            for (var k = 0; k < 4; k++)
            {
                var a = ang + k * Mathf.Pi * 0.5f;
                var rad = k % 2 == 0 ? size : size * 0.55f;
                poly[k] = pos + new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad);
            }

            DrawColoredPolygon(poly, new Color(bit.Color.R, bit.Color.G, bit.Color.B, alpha));
        }
    }

    /// <summary>巨咬瞬间的放射火花。</summary>
    private void DrawSparks(float t)
    {
        var x = (t - TChomp2End) / 0.14f;
        if (x < 0f || x >= 1f)
        {
            return;
        }

        var alpha = (1f - x) * (1f - x);
        const int n = 12;
        for (var i = 0; i < n; i++)
        {
            var ang = i * Mathf.Tau / n + 0.18f * Mathf.Sin(i * 7.7f);
            var r0 = Mathf.Lerp(0.25f, 1.15f, x);
            var r1 = r0 + 0.18f * (1f - x);
            var c = Mathf.Cos(ang);
            var sn = Mathf.Sin(ang);
            DrawLine(new Vector2(c * _a * r0, sn * _b * r0) + _shake,
                new Vector2(c * _a * r1, sn * _b * r1) + _shake,
                new Color(DevourBiteVfx.FlashColor.R, DevourBiteVfx.FlashColor.G, DevourBiteVfx.FlashColor.B, alpha),
                2.6f * (1f - x) + 0.8f, true);
        }
    }

    private void DrawFlash(float t)
    {
        var alpha = FlashPulse(t, TChomp1End, 0.09f, 0.28f) + FlashPulse(t, TChomp2End, 0.16f, 0.85f);
        if (alpha <= 0.01f)
        {
            return;
        }

        const int seg = 40;
        var poly = new Vector2[seg];
        for (var i = 0; i < seg; i++)
        {
            var ang = Mathf.Tau * i / seg;
            poly[i] = new Vector2(Mathf.Cos(ang) * _rx * 0.98f, Mathf.Sin(ang) * _ry * 0.94f) + _shake;
        }

        DrawColoredPolygon(poly, new Color(DevourBiteVfx.FlashColor.R, DevourBiteVfx.FlashColor.G, DevourBiteVfx.FlashColor.B, alpha));
    }

    // ---- 几何构建 -------------------------------------------------------------------

    private static JawData BuildJaw(float a, float b, bool top, int seed)
    {
        var rng = new Random(seed);
        var sign = top ? 1f : -1f;

        // 内沿勾边：把整段弧连成一条窄带，替代"牙床"，只为把牙齿与背景分开。
        var rim = new List<Vector2>();
        for (var i = 0; i <= 24; i++)
        {
            var ang = Mathf.Lerp(Mathf.Pi * 0.97f, Mathf.Pi * 0.03f, i / 24f);
            var p = new Vector2(a * Mathf.Cos(ang), -sign * b * Mathf.Sin(ang));
            rim.Add(p * 1.045f);
        }

        for (var i = 0; i <= 24; i++)
        {
            var ang = Mathf.Lerp(Mathf.Pi * 0.97f, Mathf.Pi * 0.03f, i / 24f);
            rim.Add(new Vector2(a * Mathf.Cos(ang), -sign * b * Mathf.Sin(ang)));
        }

        var data = new JawData
        {
            Rim = rim.ToArray(),
            Teeth = new Tooth[13],
        };

        // 牙根中点沿弧分布，牙尖朝中心。
        for (var i = 0; i < data.Teeth.Length; i++)
        {
            var u = (i + 0.5f) / data.Teeth.Length;
            var ang = Mathf.Lerp(Mathf.Pi * 0.95f, Mathf.Pi * 0.05f, u) + (float)(rng.NextDouble() - 0.5) * 0.05f;

            var basePt = new Vector2(a * Mathf.Cos(ang), -sign * b * Mathf.Sin(ang));
            var tangent = new Vector2(-a * Mathf.Sin(ang), -sign * b * Mathf.Cos(ang)).Normalized();

            // 牙长：占内径的 10%~30%，随机，少数牙明显短（缺口感）。
            var reach = 0.10f + 0.20f * (float)rng.NextDouble();
            if (rng.NextDouble() < 0.16)
            {
                reach *= 0.55f;
            }

            var inward = -basePt.Normalized();
            var length = Mathf.Min(a, b) * reach;
            var halfWidth = Mathf.Min(a, b) * (0.045f + 0.035f * (float)rng.NextDouble());
            var skew = (float)(rng.NextDouble() - 0.5) * halfWidth;

            var tip = basePt + inward * length + tangent * skew;
            var pts = new[]
            {
                basePt - tangent * halfWidth,
                basePt + tangent * halfWidth,
                tip,
            };

            var tint = 0.88f + 0.12f * (float)rng.NextDouble();
            data.Teeth[i] = new Tooth
            {
                Pts = pts,
                Color = new Color(DevourBiteVfx.ToothColor.R * tint, DevourBiteVfx.ToothColor.G * tint, DevourBiteVfx.ToothColor.B * tint, 1f),
            };
        }

        return data;
    }

    // ---- 数学小工具 -----------------------------------------------------------------

    private static float Clamp01(float x) => x < 0f ? 0f : (x > 1f ? 1f : x);

    private static float Frac(float x) => x - Mathf.Floor(x);

    private static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);

    private static float EaseInCubic(float x) => x * x * x;

    private static float EaseOutQuad(float x) => 1f - (1f - x) * (1f - x);

    private static float EaseInQuad(float x) => x * x;

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        var y = x - 1f;
        return 1f + c3 * y * y * y + c1 * y * y;
    }

    /// <summary>从 t0 开始、持续 dur 的一次脉冲（peak → 0）。</summary>
    private static float Pulse(float t, float t0, float dur, float peak)
    {
        var x = (t - t0) / dur;
        if (x < 0f || x >= 1f)
        {
            return 0f;
        }

        return peak * Mathf.Pow(1f - x, 1.5f);
    }

    private static float FlashPulse(float t, float t0, float dur, float peak)
    {
        var x = (t - t0) / dur;
        if (x < 0f || x >= 1f)
        {
            return 0f;
        }

        return peak * (1f - x) * (1f - x);
    }
}

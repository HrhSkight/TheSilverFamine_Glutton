using System;
using System.Collections.Generic;
using Godot;

namespace Glutton.Vfx;

/// <summary>
/// 「吞食」专用消耗演出：椭圆口腔先**放大逼近**，再向中间**咬合**。
///
/// 造型口径（用户 m13546）：牙齿沿**椭圆口腔**环状排列、长短歪斜不一（粗犷），**不要牙床**。
/// 所以每颗牙都沿椭圆弧取切线与内法线生成：牙根落在弧上、牙尖朝口腔中心，
/// 长度/宽度/歪斜由固定种子伪随机给出——同一张卡每次形状一致（不闪），整体不规则。
///
/// 实现方式（2026-12-09 修正）：**自建舞台**，不再依赖原版消耗 VFX 节点。
/// 早先的 Harmony 拦截挂在 <c>NCardExhaustVfx</c> 上，而手牌消耗实际走的是
/// <c>NCardExhaustQuickVfx</c>，所以一次都没触发（见 private/collab 的探伤回执）。
/// 现在由 <c>GluttonFeed.ActivelyConsume</c> 在 <c>CardCmd.Exhaust</c> 之前主动调用本类，
/// 舞台挂在战斗 UI 层、按**卡牌全局坐标**定位，与引擎的坐标空间解耦。
///
/// 全部程序生成：零贴图、零 <c>.import</c> 资源依赖。
/// </summary>
public static class DevourBiteVfx
{
    /// <summary>牙齿主体：偏暖的骨白。</summary>
    private static readonly Color ToothColor = new("F1E9D8");

    /// <summary>口腔内沿：暗红棕，替代"牙床"，只勾一条边。</summary>
    private static readonly Color RimColor = new("3A1F26");

    /// <summary>口腔深处：近乎黑的紫。</summary>
    private static readonly Color ThroatColor = new("140E1C");

    /// <summary>整段演出时长（毫秒），调用方据此决定何时让引擎开始消耗动画。</summary>
    public const int DurationMs = 600;

    /// <summary>
    /// 在 <paramref name="ui"/> 层上、以 <paramref name="globalCenter"/> 为中心播一次咬合。
    /// 位置参数一律用**全局坐标**，内部换算到舞台局部，避免父子坐标系错位。
    /// </summary>
    public static void PlayAt(CanvasItem? ui, Vector2 globalCenter, Vector2 cardSize)
    {
        if (ui == null || !GodotObject.IsInstanceValid(ui))
        {
            return;
        }

        var stage = new Node2D
        {
            Name = "GluttonBite",
            ZIndex = 512,
        };
        ui.AddChild(stage);
        stage.GlobalPosition = globalCenter;

        // 舞台局部坐标：口腔中心 = 原点（缩放也就绕中心收放）。
        var halfHeight = Mathf.Max(cardSize.Y * 0.5f, 1f);

        var throat = new Polygon2D
        {
            Polygon = Ellipse(Mathf.Max(cardSize.X * 0.74f, 40f), Mathf.Max(cardSize.Y * 0.72f, 40f), 40),
            Color = new Color(ThroatColor, 0f),
        };
        stage.AddChild(throat);

        var topJaw = BuildJaw(stage, cardSize, top: true, seed: 20261209);
        var bottomJaw = BuildJaw(stage, cardSize, top: false, seed: 77132);

        // 起始：小、远、透明（"放大逼近"的起点）。
        const float startScale = 0.55f;
        var farUp = new Vector2(0f, -halfHeight * 1.05f);
        var farDown = new Vector2(0f, halfHeight * 1.05f);
        var openUp = new Vector2(0f, -halfHeight * 0.02f);
        var openDown = new Vector2(0f, halfHeight * 0.02f);
        var biteUp = new Vector2(0f, halfHeight * 0.14f);
        var biteDown = new Vector2(0f, -halfHeight * 0.14f);

        foreach (var jaw in new[] { topJaw, bottomJaw })
        {
            jaw.Scale = new Vector2(startScale, startScale);
            jaw.Modulate = new Color(1f, 1f, 1f, 0f);
        }

        topJaw.Position = farUp;
        bottomJaw.Position = farDown;

        var tween = stage.CreateTween();
        tween.SetParallel(true);

        // ---- 1) 放大逼近（0 → 0.22s）---------------------------------------------------
        const float zoom = 0.22f;
        tween.TweenProperty(throat, "color:a", 0.80f, zoom * 0.7f);
        tween.TweenProperty(topJaw, "modulate:a", 1f, zoom * 0.6f);
        tween.TweenProperty(bottomJaw, "modulate:a", 1f, zoom * 0.6f);
        tween.TweenProperty(topJaw, "scale", Vector2.One, zoom).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(bottomJaw, "scale", Vector2.One, zoom).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(topJaw, "position", openUp, zoom).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(bottomJaw, "position", openDown, zoom).SetEase(Tween.EaseType.Out);

        // ---- 2) 一顿，然后咬合（0.24 → 0.32s）------------------------------------------
        const float biteStart = 0.24f;
        const float bite = 0.08f;
        tween.TweenProperty(topJaw, "position", biteUp, bite)
            .SetDelay(biteStart).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Back);
        tween.TweenProperty(bottomJaw, "position", biteDown, bite)
            .SetDelay(biteStart).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Back);

        // 咬合瞬间出声（用户选定的草案 2「清脆」）。
        tween.TweenCallback(Callable.From(() => BiteSound.Play(stage))).SetDelay(biteStart - 0.01f);

        // ---- 3) 口腔淡出（0.40 → 0.60s）------------------------------------------------
        tween.TweenProperty(throat, "color:a", 0f, 0.20f).SetDelay(biteStart + 0.16f);

        // ---- 4) 牙齿散场（0.44 → 0.60s）------------------------------------------------
        tween.TweenProperty(topJaw, "modulate:a", 0f, 0.16f).SetDelay(0.44f);
        tween.TweenProperty(bottomJaw, "modulate:a", 0f, 0.16f).SetDelay(0.44f);

        tween.Finished += () =>
        {
            if (GodotObject.IsInstanceValid(stage))
            {
                stage.QueueFree();
            }
        };
    }

    /// <summary>
    /// 沿椭圆上/下半弧生成一排牙：牙根在弧上、牙尖指向口腔中心。
    /// 没有牙床，只有一条很细的内沿勾边。
    /// </summary>
    private static Node2D BuildJaw(Node parent, Vector2 cardSize, bool top, int seed)
    {
        var jaw = new Node2D();
        parent.AddChild(jaw);

        var rng = new Random(seed);
        var a = Mathf.Max(cardSize.X * 0.62f, 48f);
        var b = Mathf.Max(cardSize.Y * 0.58f, 48f);
        var sign = top ? 1f : -1f;
        const int teeth = 13;

        // 内沿勾边：把整段弧连成一条窄带，替代"牙床"，只为把牙齿与背景分开。
        var rimInner = new List<Vector2>();
        var rimOuter = new List<Vector2>();
        for (var i = 0; i <= 24; i++)
        {
            var ang = Mathf.Lerp(Mathf.Pi * 0.97f, Mathf.Pi * 0.03f, i / 24f);
            var p = new Vector2(a * Mathf.Cos(ang), -sign * b * Mathf.Sin(ang));
            rimInner.Add(p);
            rimOuter.Add(p * 1.045f);
        }

        var rim = rimOuter;
        rim.AddRange(rimInner);
        jaw.AddChild(new Polygon2D
        {
            Polygon = rim.ToArray(),
            Color = RimColor,
            Antialiased = true,
        });

        // 牙根中点沿弧分布，牙尖朝中心。
        for (var i = 0; i < teeth; i++)
        {
            var u = (i + 0.5f) / teeth;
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
            jaw.AddChild(new Polygon2D
            {
                Polygon = pts,
                Color = new Color(ToothColor.R * tint, ToothColor.G * tint, ToothColor.B * tint, 1f),
                Antialiased = true,
            });
        }

        return jaw;
    }

    /// <summary>生成一个椭圆的多边形顶点（用于口腔底色）。</summary>
    private static Vector2[] Ellipse(float rx, float ry, int segments)
    {
        var pts = new Vector2[segments];
        for (var i = 0; i < segments; i++)
        {
            var t = Mathf.Tau * i / segments;
            pts[i] = new Vector2(Mathf.Cos(t) * rx, Mathf.Sin(t) * ry);
        }

        return pts;
    }
}

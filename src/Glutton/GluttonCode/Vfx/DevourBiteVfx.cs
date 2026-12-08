using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;

namespace Glutton.Vfx;

/// <summary>
/// 「吞食」专用消耗演出：椭圆口腔先**放大逼近**，再向中间**咬合**，卡牌被吞入（缩小 + 淡出）。
///
/// 造型口径（用户 m13546）：牙齿沿**椭圆口腔**环状排列、长短歪斜不一（粗犷），**不要牙床**。
/// 所以每颗牙都沿椭圆弧取切线与内法线生成：牙根落在弧上、牙尖朝口腔中心，
/// 长度/宽度/歪斜由固定种子伪随机给出——同一张卡每次形状一致（不闪），整体不规则。
///
/// 实现方式：**拦截 <see cref="NCardExhaustVfx.PlayAnimation"/>**（见 <c>Patches/DevourExhaustVfxPatch</c>），
/// 复用原版搭好的舞台（原版 <c>Create()</c> 已把卡牌节点摘进 VFX 容器），
/// 卡牌回收仍归原版 <c>_ExitTree</c>，最后只 <c>QueueFree</c> 本 VFX 节点。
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

    // ---- 待播标记：吞食流程在 Exhaust 之前登记，VFX 侧消费掉 --------------------------
    private static readonly HashSet<CardModel> Pending = new(ReferenceEqualityComparer.Instance);

    /// <summary>登记一张"即将被吞食"的牌，让它的消耗动画换成咬合。</summary>
    public static void Mark(CardModel? card)
    {
        if (card == null)
        {
            return;
        }

        // 兜底：这张牌没有可视节点时标记没人消费，别让它无限增长。
        if (Pending.Count > 64)
        {
            Pending.Clear();
        }

        Pending.Add(card);
    }

    /// <summary>取走标记（一次性）。返回 true 表示这张牌的消耗动画应换成咬合。</summary>
    public static bool TryConsume(CardModel? card) => card != null && Pending.Remove(card);

    /// <summary>在已经搭好的原版 VFX 舞台上播放咬合动画。</summary>
    public static void Play(NCardExhaustVfx host, NCard card, Vector2 hostPosition, Control cardContainer)
    {
        // 诊断行：0.5.4.1 的「动画没播放」排查需要确认到底有没有进到这里。
        MainFile.Logger.Info("[Glutton] bite vfx play: " + (card.Model?.Id.Entry ?? "?")
            + " size=" + card.Size + " container=" + cardContainer.Size);

        host.GlobalPosition = hostPosition;
        card.PivotOffset = card.Size / 2f;
        card.Position = cardContainer.Size / 2f;

        var center = card.Position;
        var halfHeight = Mathf.Max(card.Size.Y * 0.5f, 1f);

        // 口腔底色：画在卡牌背后（插到容器前一位）。
        var throat = new Polygon2D
        {
            Polygon = Ellipse(card.Size.X * 0.74f, card.Size.Y * 0.72f, 40),
            Color = new Color(ThroatColor, 0f),
            Position = center,
        };
        host.AddChild(throat);
        host.MoveChild(throat, 0);

        var topJaw = BuildJaw(host, card.Size, top: true, seed: 20261209);
        var bottomJaw = BuildJaw(host, card.Size, top: false, seed: 77132);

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

        topJaw.Position = center + farUp;
        bottomJaw.Position = center + farDown;

        var tween = host.CreateTween();
        tween.SetParallel(true);

        // ---- 1) 放大逼近（0 → 0.22s）---------------------------------------------------
        const float zoom = 0.22f;
        tween.TweenProperty(throat, "color:a", 0.80f, zoom * 0.7f);
        tween.TweenProperty(topJaw, "modulate:a", 1f, zoom * 0.6f);
        tween.TweenProperty(bottomJaw, "modulate:a", 1f, zoom * 0.6f);
        tween.TweenProperty(topJaw, "scale", Vector2.One, zoom).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(bottomJaw, "scale", Vector2.One, zoom).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(topJaw, "position", center + openUp, zoom).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(bottomJaw, "position", center + openDown, zoom).SetEase(Tween.EaseType.Out);

        // ---- 2) 一顿，然后咬合（0.24 → 0.32s）------------------------------------------
        const float biteStart = 0.24f;
        const float bite = 0.08f;
        tween.TweenProperty(topJaw, "position", center + biteUp, bite)
            .SetDelay(biteStart).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Back);
        tween.TweenProperty(bottomJaw, "position", center + biteDown, bite)
            .SetDelay(biteStart).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Back);

        // 咬合瞬间出声（用户选定的草案 2「清脆」）。
        tween.TweenCallback(Callable.From(() => BiteSound.Play(host))).SetDelay(biteStart - 0.01f);

        // ---- 3) 卡牌被吞入（与咬合同时）------------------------------------------------
        tween.TweenProperty(card, "scale", new Vector2(0.18f, 0.18f), 0.18f)
            .SetDelay(biteStart).SetEase(Tween.EaseType.In);
        tween.TweenProperty(card, "modulate:a", 0f, 0.14f).SetDelay(biteStart + 0.10f);
        tween.TweenProperty(throat, "color:a", 0f, 0.20f).SetDelay(biteStart + 0.16f);

        // ---- 4) 牙齿散场（0.44 → 0.60s）------------------------------------------------
        tween.TweenProperty(topJaw, "modulate:a", 0f, 0.16f).SetDelay(0.44f);
        tween.TweenProperty(bottomJaw, "modulate:a", 0f, 0.16f).SetDelay(0.44f);

        tween.Finished += () =>
        {
            if (GodotObject.IsInstanceValid(host))
            {
                host.QueueFree();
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

            // 牙长：占内径的 12%~26%，随机，少数牙明显短（缺口感）。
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

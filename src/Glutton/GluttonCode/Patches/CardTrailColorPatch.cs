using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace Glutton.Patches;

/// <summary>
/// 把贪食的卡牌拖尾从铁甲战士的橙红改成银白。
///
/// 为什么要在运行时改：<see cref="MegaCrit.Sts2.Core.Models.PlaceholderCharacterModel"/> 让本角色复用
/// <c>res://scenes/vfx/card_trail_ironclad.tscn</c>，而拖尾的颜色全部写死在该场景里——
/// <c>Trails/OuterTrail</c> 的 modulate 是橙红 (1, 0.169, 0, 0.75)、<c>Trails/InnerTrail</c> 是金黄
/// (1, 0.827, 0, 0.5)，两张贴图（trail.png 32×32、trail2.png 64×64）本身是白灰的，全靠 modulate 上色。
/// 场景文件是 .tscn，PckPacker 不支持打包 .tscn（遇到会跳过整包），贴图路径又写死成
/// <c>res://images/packed/vfx/trail.png</c>（我们只能写 <c>res://Glutton/</c>），所以换不了贴图，
/// 只能在实例化之后改颜色。
///
/// 主题：紫黑（卡框/描边）负责「结构」，银白（拖尾/能量球光圈）负责「光」，两侧都不要再出现金色。
/// </summary>
[HarmonyPatch(typeof(NCardTrailVfx), nameof(NCardTrailVfx.Create))]
public static class CardTrailColorPatch
{
    /// <summary>外层拖尾：偏冷的银灰，带一点透明免得糊住卡面。</summary>
    private static readonly Color OuterColor = new("DCE6F5");

    /// <summary>内层拖尾：纯白高光。</summary>
    private static readonly Color InnerColor = new("FFFFFF");

    /// <summary>火星粒子：略亮的银白，比外层更「冷」，在紫黑背景上才跳得出来。</summary>
    private static readonly Color SparkColor = new("EAF1FF");

    [HarmonyPostfix]
    public static void Postfix(Control card, string characterTrailPath, NCardTrailVfx? __result)
    {
        if (__result == null)
        {
            return;
        }

        // 只处理我们角色的卡，别把别的角色的拖尾也染成银白。
        if (card is not NCard nCard || nCard.Model?.Owner?.Character is not global::Glutton.Character.Glutton)
        {
            return;
        }

        // Trails/OuterTrail 与 Trails/InnerTrail 是场景里的两个 Line2D；它们的 modulate 不会被
        // NCardTrailVfx._Ready 覆盖（那里只 tween Sprites 节点的 alpha），所以在这里改一次就够。
        if (__result.GetNodeOrNull<Line2D>("Trails/OuterTrail") is { } outer)
        {
            outer.Modulate = OuterColor;
        }

        if (__result.GetNodeOrNull<Line2D>("Trails/InnerTrail") is { } inner)
        {
            inner.Modulate = InnerColor;
        }

        // 火星：父子 modulate 是相乘关系，_Ready 会把 Sprites 拉到白色，这里改粒子自身的 SelfModulate。
        if (__result.GetNodeOrNull<Node2D>("Sprites") is { } sprites)
        {
            foreach (CpuParticles2D spark in sprites.GetChildren().OfType<CpuParticles2D>())
            {
                spark.SelfModulate = SparkColor;
            }
        }
    }
}

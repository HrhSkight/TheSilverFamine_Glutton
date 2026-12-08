using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;

namespace Glutton.Patches;

/// <summary>
/// 把「被吞食」卡牌的消耗动画从原版的<b>侵蚀溶解</b>换成<b>咬合</b>（见 <see cref="Vfx.DevourBiteVfx"/>）。
///
/// 为什么补丁打在 <see cref="NCardExhaustVfx.PlayAnimation"/> 上：
/// 消耗动画的唯一出口是 <c>CardPileCmd.Add(..., PileType.Exhaust, ...)</c> 里的那段 tween 回调——
/// 它先 <c>NCardExhaustVfx.Create(node)</c>（把卡牌节点从手牌摘进 VFX 容器），再
/// <c>TaskHelper.RunSafely(vfx.PlayAnimation())</c>。换 Create 的返回值类型不兼容（返回具体类），
/// 而换 PlayAnimation 正好是"舞台已就位、只差表演"的位置，且不会影响任何堆栈/历史记账。
///
/// 只对**吞食**生效：标记由 <c>GluttonFeed.ActivelyConsume(..., isEating: true)</c> 打；
/// 「狼吞虎咽」这类批量消耗不登记，保持原版溶解动画。
/// </summary>
[HarmonyPatch(typeof(NCardExhaustVfx), nameof(NCardExhaustVfx.PlayAnimation))]
public static class DevourExhaustVfxPatch
{
    // 三个私有字段：卡牌节点、舞台坐标、卡牌所处的容器。
    private static AccessTools.FieldRef<NCardExhaustVfx, NCard>? _cardNode;
    private static AccessTools.FieldRef<NCardExhaustVfx, Vector2>? _position;
    private static AccessTools.FieldRef<NCardExhaustVfx, Control>? _container;

    [HarmonyPrefix]
    public static bool Prefix(NCardExhaustVfx __instance)
    {
        try
        {
            _cardNode ??= AccessTools.FieldRefAccess<NCardExhaustVfx, NCard>("_cardNode");
            _position ??= AccessTools.FieldRefAccess<NCardExhaustVfx, Vector2>("_position");
            _container ??= AccessTools.FieldRefAccess<NCardExhaustVfx, Control>("_cardParentContainer");

            var card = _cardNode(__instance);
            var container = _container(__instance);
            if (card?.Model is not { } model || container == null)
            {
                return true;
            }

            // 不是吞食 → 交回原版溶解动画。
            if (!Vfx.DevourBiteVfx.TryConsume(model))
            {
                return true;
            }

            // 咬合演出单独 try：失败要留证据（2026-12-09 用户报「动画完全没有播放」）。
            try
            {
                Vfx.DevourBiteVfx.Play(__instance, card, _position(__instance), container);
                return false;
            }
            catch (System.Exception ex)
            {
                Godot.GD.PrintErr("[Glutton] bite vfx failed: " + ex);
                return true;
            }
        }
        catch
        {
            // 演出永远是"锦上添花"：任何意外都退回原版，绝不让它把消耗流程打断。
            return true;
        }
    }
}

/**
 * GluttonVfx —— 本 mod 唯一的"表现层"出入口。
 *
 * 为什么单独开一个文件：
 * 1. 多人（确定性锁步）下，**逻辑路径里不能出现本地耗时**。任何 `await` 动画都会让该端
 *    的行动队列推进变慢，与其它端错拍。所以这里所有方法都是"发起即返回"（fire-and-forget），
 *    调用方拿到的是 `void`，不可能误 await。
 * 2. 把 Godot/节点相关的 using 收在这一个文件里，业务代码（Cards/Powers/Relics）保持
 *    纯数据逻辑，日后引擎改 API 只需改这里。
 * 3. 整段 try/catch：表现层失败绝不能影响机制结算（v0.0.1 的启动崩溃就是同类问题）。
 *
 * 约束：只能用游戏自带的 VFX 场景（PckPacker 不支持打包 .tscn），不能自己造场景。
 */

using System;
using Glutton.Mechanics;
using Glutton.Vfx;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Cards;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;

namespace Glutton.Api;

/// <summary>表现层封装：只负责"播放一下"，不参与任何逻辑判定。</summary>
public static class GluttonVfx
{
    /// <summary>
    /// 吞食演出：只有本地玩家放，按卡牌节点的**全局坐标**定位舞台。
    /// 由 <c>GluttonFeed.ActivelyConsume</c> 在消耗前调用（fire-and-forget，不阻塞逻辑）。
    /// </summary>
    public static void PlayDevourBite(CardModel? card)
    {
        if (card == null)
        {
            return;
        }

        try
        {
            if (!MegaCrit.Sts2.Core.Context.LocalContext.IsMe(card.Owner))
            {
                return;
            }

            var room = NCombatRoom.Instance;
            var node = NCard.FindOnTable(card, card.Pile?.Type);
            if (room?.Ui == null || node == null)
            {
                return;
            }

            var center = node.GlobalPosition + node.Size / 2f;
            MainFile.Logger.Info("[Glutton] bite vfx play: " + card.Id.Entry + " size=" + node.Size + " center=" + center);
            Vfx.DevourBiteVfx.PlayAt(room.Ui, center, node.Size);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn("[Glutton] bite vfx failed: " + ex.Message);
        }
    }

    /// <summary>
    /// 给"这张牌获得了某个临时状态（例如本回合保留）"一个短暂提示。
    /// 复用原版卡牌变换闪光场景；找不到卡牌节点时静默跳过。
    /// </summary>
    /// <remarks>
    /// 返回 void 是刻意的：调用点无法 await，也就不会把本地动画时长带进逻辑路径。
    /// </remarks>
    public static void PlayRetainShine(CardModel card)
    {
        _ = PlayRetainShineAsync(card);
    }

    /// <summary>
    /// 「这张牌永久变强了」的提示（银质手铠成长时用）。复用同一套闪光，语义不同而已。
    /// </summary>
    public static void PlayUpgradeShine(CardModel card)
    {
        _ = PlayRetainShineAsync(card);
    }

    private static async System.Threading.Tasks.Task PlayRetainShineAsync(CardModel card)
    {
        try
        {
            NCard? cardNode = NCard.FindOnTable(card, null) ?? NCard.FindOnTable(card, PileType.Play);

            // 打出瞬间卡牌节点可能还在飞向出牌区，等一帧再找一次
            // （v0.5.3.1 反馈 2：银质手铠永久成长时玩家什么也看不到，就是这里取不到节点）。
            if (cardNode == null)
            {
                if (Engine.GetMainLoop() is SceneTree tree)
                {
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }

                cardNode = NCard.FindOnTable(card, null) ?? NCard.FindOnTable(card, PileType.Play);
            }

            if (cardNode == null)
            {
                MainFile.Logger.Info("[GluttonVfx] 找不到卡牌节点，跳过闪光：" + card.Id.Entry);
                return;
            }

            NCardTransformShineVfx? shine = NCardTransformShineVfx.Create(cardNode, card, null);
            if (shine != null)
            {
                await shine.PlayShineAndReveal();
            }
        }
        catch (Exception ex)
        {
            // 纯表现层，失败不影响机制。
            MainFile.Logger.Warn("[GluttonVfx] 闪光提示失败：" + ex.Message);
        }
    }

    /// <summary>
    /// 「相食」的施法演出：血红地刺从脚下爆开（复用原版 <c>NSpikeSplashVfx</c>）。
    ///
    /// 放在这里而不是卡牌文件里，是为了守住多人纪律 R7——`Cards/` 下不允许出现
    /// Godot/节点命名空间；战斗房间不存在时静默跳过。
    /// </summary>
    public static void PlaySpikeSplash(Creature? creature)
    {
        try
        {
            if (creature == null || NCombatRoom.Instance == null)
            {
                return;
            }

            creature.GetBackVfxContainer()?.AddChildSafely(NSpikeSplashVfx.Create(creature, VfxColor.Red));
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn("[GluttonVfx] 地刺演出失败：" + ex.Message);
        }
    }

    /// <summary>
    /// 银质液滴打出并挂上「银质装填」时通知环绕管理器：
    /// 该液滴的环绕物留在轨道上，下回合不再因消耗而消失。
    /// </summary>
    public static void NotifySilverDropletReloadStarted(Player player, CardModel droplet)
    {
        try
        {
            Vfx.SilverOrbitVfx.NotifyDropletReloadStarted(player, droplet);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn("[GluttonVfx] 液滴装填通知失败：" + ex.Message);
        }
    }

    /// <summary>
    /// 「银质装填」结算、新建火铳加入手牌后通知环绕管理器：
    /// 把待装的液滴环绕物原地变为火铳。
    /// </summary>
    public static void NotifySilverReloadResolved(Player player, IReadOnlyList<CardModel> muskets)
    {
        try
        {
            Vfx.SilverOrbitVfx.NotifyReloadResolved(player, muskets);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn("[GluttonVfx] 液滴转化为火铳通知失败：" + ex.Message);
        }
    }
}

/** 
 * GourmetCard —— 所有「佳肴」的基类。
 *
 * 实现思路：
 * 1. 佳肴有两个身份：一是指定费用打出的牌，二是被吞食的"食材"。
 * 2. 用户口径（m02756）：「主动消耗」= 除虚无外所有回合内消耗方式，包括吞食。
 *    所以佳肴的效果只在"被消耗"时触发，而不是"被打出"时触发。
 * 3. 于是把效果统一写在 `OnActivelyConsumed`：
 *    - 打出：牌本身带 Exhaust，`OnPlay` 先触发效果，随后牌被消耗；
 *    - 吞食：`GluttonFeed.Eat` 在 Exhaust 之后显式调用 `OnActivelyConsumed`。
 *    两条路径都只走一次效果，不会重复。
 * 4. 佳肴不写 `OnPlay`，只写 `OnActivelyConsumed`，避免两处逻辑分叉。
 */

using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Api;

/// <summary>
/// 佳肴基类：Token 稀有度 + 消耗 + 「佳肴」标签，效果统一在 OnActivelyConsumed 里实现。
/// </summary>
public abstract class GourmetCard(int baseCost, CardType type, TargetType target, bool showInCardLibrary = true)
    : GluttonTokenCard(baseCost, type, target, showInCardLibrary)
{
    /// <summary>「佳肴」标签：所有「每消耗/吞食一张佳肴」的效果靠它识别。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Gourmet];

    /// <summary>
    /// 打出佳肴：先结算"主动消耗"效果，再让引擎按 Exhaust 关键词把它送进消耗堆。
    /// play 可能为 null —— 被吞食触发时没有 CardPlay 上下文。
    /// </summary>
    protected sealed override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await ConsumeOnce(ctx, play);
    }

    /// <summary>
    /// 佳肴被主动消耗时做什么。打出、被吞食、被外部效果消耗都会调用这里，实现方不要再去写 OnPlay。
    /// </summary>
    public virtual Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play) => Task.CompletedTask;

    private bool _effectDone;

    /// <summary>
    /// 保证「主动消耗」效果全局只跑一次。三条入口（打出 / 被吞食 / 被外部效果消耗）都走这里。
    /// </summary>
    /// <remarks>
    /// v0.9.2 反馈 1：「发光水」这类原版效果直接 `CardCmd.Exhaust` 烧掉手牌，
    /// 不经过本 mod 的 `GluttonFeed.ActivelyConsume`，所以佳肴效果一次都没触发。
    /// 修法是在 `AfterCardExhausted` 里补一次 —— 但打出的牌自己带 Exhaust，
    /// 那一下也会走到这里，于是必须用标记去重，否则一张牌会结算两遍。
    /// </remarks>
    /// <summary>
    /// 本次消耗是否来自「吞食」。v0.5.4.10 反馈 2：「线面」这类写「被吞食时」的效果，
    /// 必须能把吞食和被手动打出/被外部效果烧掉区分开。
    /// </summary>
    public bool ConsumedByDevour { get; private set; }

    internal async Task ConsumeOnce(PlayerChoiceContext ctx, CardPlay? play, bool devoured = false)
    {
        if (_effectDone)
        {
            return;
        }

        _effectDone = true;
        ConsumedByDevour = devoured;
        MainFile.Logger.Info($"[Glutton] consume fired: {Id.Entry} owner={Owner?.NetId} devoured={devoured}");
        await OnActivelyConsumed(ctx, play);
    }

    /// <summary>吞食入口：`GluttonFeed.Eat` 专用，标记本次消耗来自吞食。</summary>
    internal Task ConsumeAsDevoured(PlayerChoiceContext ctx) => ConsumeOnce(ctx, null, devoured: true);

    /// <summary>
    /// 克隆必须从"干净状态"开始。`AbstractModel.MutableClone()` 用的是 `MemberwiseClone()`，
    /// 会把 <see cref="_effectDone"/> 一起复制过去 —— 对一个已经生效过的佳肴做克隆（回头客、
    /// 米线、多莉的镜子…），克隆体一出生就带 `true`，永远哑火（探伤 2026-12-07 P0）。
    /// </summary>
    protected override void AfterCloned()
    {
        base.AfterCloned();
        _effectDone = false;
        ConsumedByDevour = false;
    }

    /// <summary>
    /// 牌离开消耗堆 = 重新可用，清掉一次性闸门（寻香这类"从消耗堆捞回来"的路径）。
    /// </summary>
    /// <remarks>
    /// 这个方法会派发给**每一张**换堆的牌，所以必须用 `ReferenceEquals` 过滤，
    /// 否则别的牌移堆会把本牌的闸门清掉，变成同一张牌结算两次。
    /// </remarks>
    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (ReferenceEquals(card, this)
            && oldPileType == PileType.Exhaust
            && Pile?.Type != PileType.Exhaust)
        {
            _effectDone = false;
            ConsumedByDevour = false;
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// 兜底入口：任何「非虚无」的消耗都算主动消耗（用户口径 m02756）。
    /// </summary>
    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (causedByEthereal || !ReferenceEquals(card, this))
        {
            return;
        }

        await ConsumeOnce(choiceContext, null);
    }
}

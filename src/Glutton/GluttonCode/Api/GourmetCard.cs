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
        await OnActivelyConsumed(ctx, play);
    }

    /// <summary>
    /// 佳肴被主动消耗时做什么。打出与被吞食都会调用这里，实现方不要再去写 OnPlay。
    /// </summary>
    public virtual Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play) => Task.CompletedTask;
}

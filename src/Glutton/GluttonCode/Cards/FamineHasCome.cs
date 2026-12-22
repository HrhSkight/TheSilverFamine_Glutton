/**
 * FamineHasCome（荒灾已至）—— 设计稿：2 费能力（稀有），每当你获得饥涸时，所有敌人获得 1 层饥涸。
 * 升级：固有。
 *
 * 实现要点：
 * 1. "获得饥涸"这件事由 `GluttonFeed.GainFamished` 统一广播（`GluttonPower.OnFamishedChanged`），
 *    所以敌人被别的牌浇饥涸、遗物加饥涸等路径都能触发，不需要每张产粮牌各自通知。
 * 2. 计数口径用"每次获得给 1 层"，不是"每层给 1 层"：设计稿写的是「每当你获得饥涸时」，
 *    一次获得 3 层也只浇 1 层。想改成按层，把 `Amount` 换成 `delta` 即可（改动点只有一行）。
 * 3. 敌人身上的饥涸只体现为力量下降（FamishedPower 里 `!creature.IsPlayer` 直接跳过血上限结算），
 *    所以这张牌不会把敌人的最大生命打崩。
 */

using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>荒灾已至：自己每次涨饥涸，全场敌人跟着涨。</summary>
public class FamineHasCome : GluttonCard
{
    public FamineHasCome() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<FamineHasComePower>(1m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<FamineHasComePower>(
            ctx, Owner.Creature, DynamicVars["FamineHasComePower"].IntValue, Owner.Creature, this);
    }

    /// <summary>升级：获得固有（设计稿升级值，费用与效果本身不变）。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

/**
 * RushTheDish（催菜）—— 设计稿：1 费技能（罕见），固有，抽 3 张牌，获得 1 层饥涸；消耗。
 * 升级：0 费。
 *
 * 实现要点：
 * 1. 固有 + 消耗 一起写在 `CanonicalKeywords` 里；升级只降费，不加/不减关键词。
 * 2. 抽牌走 `CardPileCmd.Draw`（原版同一入口，会正常触发"抽到牌"的钩子）；
 *    饥涸走 `GluttonFeed.GainFamished`，这样「荒灾已至」「厌食症」这些联动都会正常响应。
 * 3. 先抽后加饥涸：万一抽到「厌食症」这类"按饥涸结算"的牌，顺序更符合直觉（先看到牌，再付代价）。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>催菜：固有抽三张，付一层饥涸。</summary>
public class RushTheDish : GluttonCard
{
    public RushTheDish() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Innate, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.IntValue, Owner);
        await GluttonFeed.GainFamished(ctx, Owner, 1, this);
    }

    /// <summary>升级：1 费 → 0 费（设计稿升级值）。</summary>
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    /// <summary>金边（条件已满足）：当前是第一回合。</summary>
    protected override bool ShouldGlowGoldInternal => IsFirstTurn();
}

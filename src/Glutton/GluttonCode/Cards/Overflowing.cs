using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「满溢」：0 费稀有技能，获得 3 层饱食、1 点能量（升级 2 点）、抽 2 张牌，消耗。
 * 它是饱食轴的"爆发起手"：0 费净赚 1 能量 + 2 张牌，代价是立刻给饱食（有「终盘」时会变成饥涸）。
 * 实现要点：
 *   1) 三个效果都用变量（SatedPower / Energy / Cards），卡面数字与代码同源；
 *   2) 饱食走 GluttonFeed.GainSated，能量走 PlayerCmd.GainEnergy，抽牌走 CardPileCmd.Draw；
 *   3) 抽牌用精确张数而不是 CommonActions.Draw，避免 Cards 变量语义在不同重载间不一致。
 */
public class Overflowing : GluttonCard
{
    public Overflowing() : base(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<SatedPower>(3),
        new EnergyVar("Energy", 2),
        new CardsVar(1)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await GluttonFeed.GainSated(ctx, Owner, DynamicVars["SatedPower"].IntValue, this);
        await PlayerCmd.GainEnergy(DynamicVars["Energy"].IntValue, Owner);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.IntValue, Owner);
    }

    /// <summary>升级：抽牌 1 → 2；能量固定为 2，饱食固定为 3 层。</summary>
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);

    /// <summary>金边（条件已满足）：本回合还能获得饱食。</summary>
    protected override bool ShouldGlowGoldInternal => CanGainSated();
}

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「罪与罚」：X 费普通技能，消耗；获得 X 层饱食，并获得 X 层饥涸（升级后各 +1）。
 *
 * 它是"借贷"卡：一次性把两条轴同时推高。饱食留着回合结束回血，饥涸则是立刻开始还的债
 * （掉力量、掉血上限），所以它既是产粮卡，也是饥涸轴的启动器 ——
 * 与「厌食症」「理智坍塌」这类"按饥涸层数吃收益"的卡天然配合。
 *
 * 实现要点：
 *   1) X 费由引擎提供：覆写 HasEnergyCostX，然后用 ResolveEnergyXValue() 读实际支付的能量；
 *   2) 升级的"+1"用一个独立的 IntVar("Bonus") 表示，默认 0、升级 +1，
 *      这样 X 仍然由玩家选择，只有固定加点被升级抬高；
 *   3) 饱食走 GainSated（会被「终盘」转成饥涸），饥涸走 GainFamished，顺序上先饱食后饥涸。
 */
public class SinAndPunishment : GluttonCard
{
    public SinAndPunishment() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>X 费：不写死费用，由打出的能量决定。</summary>
    protected override bool HasEnergyCostX => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        // 只声明"升级加点"这一个变量：X 本身由玩家支付，卡面用 X+{Bonus} 表达。
        new IntVar("Bonus", 0m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int x = ResolveEnergyXValue();
        int bonus = DynamicVars["Bonus"].IntValue;

        // 支付 X 点能量的牌，X=0 时不该白送一层，所以完全按 X + 加点结算。
        int amount = x + bonus;
        if (amount <= 0)
        {
            return;
        }

        await GluttonFeed.GainSated(ctx, Owner, amount, this);
        await GluttonFeed.GainFamished(ctx, Owner, amount, this);
    }

    /// <summary>升级：额外的 +1 层饱食与饥涸。</summary>
    protected override void OnUpgrade() => DynamicVars["Bonus"].UpgradeValueBy(1m);
}

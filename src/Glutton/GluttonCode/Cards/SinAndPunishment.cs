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
 *   2) 升级的"+1"**不**用独立的数值变量表示（v0.3.3 修复，v0.3.2 反馈 1）：
 *      旧版声明了一个默认值为 0 的 IntVar 并在描述里写 "X+{Bonus}"，
 *      未升级时卡面会显示成 "X+0"，玩家看不出这张牌到底会消耗多少能量。
 *      改成原版 MALAISE 的写法——描述写 "X{IfUpgraded:show:+1}"，代码用 IsUpgraded 判定，
 *      未升级时卡面是干净的 "X"。
 *   3) 饱食走 GainSated（会被「终盘」转成饥涸），饥涸走 GainFamished，顺序上先饱食后饥涸。
 */
public class SinAndPunishment : GluttonCard
{
    public SinAndPunishment() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>X 费：不写死费用，由打出的能量决定。</summary>
    protected override bool HasEnergyCostX => true;

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int x = ResolveEnergyXValue();

        // v0.9 预改动 #1：结算量由 X 改为 2X（X=0 时仍不该白送，所以先乘再判）。
        // 升级的 +1 是"层数 +1"，不参与乘 2 —— 与描述里的 2X{IfUpgraded:show:+1} 对齐。
        int amount = 2 * x + (IsUpgraded ? 1 : 0);
        if (amount <= 0)
        {
            return;
        }

        await GluttonFeed.GainSated(ctx, Owner, amount, this);
        await GluttonFeed.GainFamished(ctx, Owner, amount, this);
    }

    /// <summary>升级：额外的 +1 层，只体现在描述里的 X+1（没有独立数值变量）。</summary>
    protected override void OnUpgrade()
    {
    }
}

using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 吸收（v5 新增）：1 费稀有能力，每当饱食增减一层，本回合获得 1 层敏捷；升级「固有」。
 *
 * 实现要点：
 *   1) 触发口是 `GluttonPower.OnSatedChanged`（v0.6.0 新加的钩子），
 *      `GluttonFeed.GainSated` / `LoseSated` 都会派发，delta 带符号；
 *      所以「获得」与「失去」用同一个入口，不需要写两套判断。
 *   2) 「本回合」的敏捷由 `AbsorbPower` 自己记账，回合结束反向扣回
 *      —— 引擎的 `TemporaryDexterityPower` 是抽象类，不能直接 Apply。
 *   3) 升级只加「固有」：这是能力牌，费用与数值都不动。
 */
public class Absorb : GluttonCard
{
    public Absorb() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<AbsorbPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

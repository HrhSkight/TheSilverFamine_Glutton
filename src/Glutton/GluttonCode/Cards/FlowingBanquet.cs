using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「流水席」（R25）：1 费稀有能力，在你的回合开始时，消耗你手牌最左侧的牌，然后抽 2 张牌
 * （升级为「固有」）。
 * 它是「消耗堆轴」的发动机：把"手牌里没用的牌"自动变成"每回合多抽两张"，
 * 与「须尽欢 / 万食之宴 / 银质汤匙」这些吃消耗堆的牌形成正反馈。
 * 实现要点：
 *   1) 效果挂在能力 Power（FlowingBanquetPower）上，卡片本体只负责把能力挂到自己身上；
 *   2) 抽牌数做成 Cards 变量（2），并且**把变量值当作 Power 的 Amount 传过去**，
 *      这样调数值只需要改卡面变量，Power 里不再出现魔数；
 *   3) 防重复：Power 是 StackType.Single，重复打出只刷新层数，不会叠加多次消耗。
 */
public class FlowingBanquet : GluttonCard
{
    public FlowingBanquet() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 把「每回合抽几张」作为 Amount 传给能力：Power 内部直接按 Amount 抽牌。
        await PowerCmd.Apply<FlowingBanquetPower>(ctx, Owner.Creature,
            DynamicVars.Cards.IntValue, Owner.Creature, this);
    }

    /// <summary>升级：获得「固有」（设计稿 R25 的升级项），保证第一回合就能开始转。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

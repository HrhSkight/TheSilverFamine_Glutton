using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「拉丝土豆饼」：2 费 TOKEN 佳肴，消耗；主动消耗时在"这个回合 + 接下来三个回合"
 * 的开始各获得 6 拉伸（升级 8）。
 *
 * 实现要点：
 *   1) 「拉伸」是原版 `StretchPower`（拉伸层数让格挡牌多给格挡），直接 Apply，不要自造；
 *   2) 本回合那次立即发：卡牌是在回合中间被吞食的，"回合开始"早已过去，所以要补一次；
 *   3) 之后两个回合交给 `PotatoPancakePower` 排程（Amount = 2），它每回合发一次并自减；
 *   4) 两处用同一个 `PowerVar<StretchPower>`，卡面才有一个变量可以高亮升级。
 */
public class PotatoPancake : GourmetCard
{
    public PotatoPancake() : base(2, CardType.Skill, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<StretchPower>(6m),
        // 之后的回合数也是变量（与「分子寿司」同一写法）：卡面 {PotatoPancakePower:diff()} 与实发次数同源。
        new PowerVar<PotatoPancakePower>(3m),
    ];

    public override async Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play)
    {
        int stretch = DynamicVars["StretchPower"].IntValue;

        // 本回合立刻给一次（回合开始已经过去了）。
        await PowerCmd.Apply<StretchPower>(ctx, Owner.Creature, stretch, Owner.Creature, this);

        // 之后 N 个回合各一次（v0.5.3.6 反馈 3：2 → 3；N 走变量）。
        int turns = DynamicVars["PotatoPancakePower"].IntValue;
        await PowerCmd.Apply<PotatoPancakePower>(ctx, Owner.Creature, turns, Owner.Creature, this);
        if (Owner.Creature.GetPower<PotatoPancakePower>() is { } scheduled)
        {
            scheduled.Stretch = stretch;
        }
    }

    /// <summary>升级：拉伸 8 → 10（设计稿升级列）。</summary>
    protected override void OnUpgrade() => DynamicVars["StretchPower"].UpgradeValueBy(2m);
}

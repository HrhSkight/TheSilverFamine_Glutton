using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「分子寿司」：2 费 TOKEN 佳肴，消耗；主动消耗时，在接下来的 3 个回合开始时
 * 各获得 1 层饱食（升级 4 个回合）。
 *
 * 为什么用 Power 而不是卡牌自己记账：
 *   "接下来 N 个回合开始时各 +1 饱食"是典型的跨回合持续效果，卡牌打出后已经被消耗，
 *   不可能再收到回合开始钩子。所以把 N 存进一个 Counter 型 Power，
 *   由 Power 在 BeforeHandDraw（抽牌阶段之前，原版 CreativeAiPower 同一时机）里结算。
 */
public class MolecularSushi : GourmetCard
{
    public MolecularSushi() : base(2, CardType.Skill, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>剩余回合数（升级 3 → 4）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MolecularSushiPower>(1m)];

    public override async Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play)
    {
        // v0.5.3.6 反馈 2：「在这个回合和接下来的 1(2) 个回合」——
        // 本回合那一跳当场发（回合开始早已过去），之后的 N 个回合交给 Power 排程。
        await MolecularSushiPower.SushiTick(ctx, Owner, this);

        await PowerCmd.Apply<MolecularSushiPower>(
            ctx, Owner.Creature, DynamicVars["MolecularSushiPower"].IntValue, Owner.Creature, this);
    }

    /// <summary>升级：3 → 4 个回合。</summary>
    protected override void OnUpgrade() => DynamicVars["MolecularSushiPower"].UpgradeValueBy(1m);
}

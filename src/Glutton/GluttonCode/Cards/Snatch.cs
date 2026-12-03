using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「夺食」（R66）：2 费普通攻击，造成 8 伤害 3 次（升级 10×3），获得 2 层饥涸。
 * 它是「饥涸轴」的中期爆发：用 2 层饥涸（= -2 力量、-2 生命上限）换 24 点总伤害，
 * 与「啃噬」的零费小额形成"小额铺层 / 大额兑现"的节奏差。
 * 实现要点：
 *   1) 三段伤害用 HitCountVar(3)，并把它传给 CommonActions.CardAttack 的 hitCount 参数，
 *      保证"打几次"与卡面 {HitCount:diff()} 完全同源；
 *   2) 饥涸层数用 PowerVar<FamishedPower>(2)，升级只加伤害、不加饥涸（设计稿如此）；
 *   3) 伤害倍率与层数都不写死，避免以后调数值时改漏一处。
 */
public class Snatch : GluttonCard
{
    public Snatch() : base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8, ValueProp.Move),
        new HitCountVar(3),
        new PowerVar<FamishedPower>(2)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：按 HitCount 变量连打 N 次（默认 3 次，每次伤害取 Damage 变量）。
        await CommonActions.CardAttack(this, play, DynamicVars["HitCount"].IntValue).Execute(ctx);

        // 第二步：结算代价——获得 FamishedPower 变量层饥涸（默认 2 层）。
        await GluttonFeed.GainFamished(ctx, Owner, DynamicVars["FamishedPower"].IntValue, this);
    }

    /// <summary>升级：单次伤害 8 → 10（设计稿 R66 的升级值，段数不变）。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

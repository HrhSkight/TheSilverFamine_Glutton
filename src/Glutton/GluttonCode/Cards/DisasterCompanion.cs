using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 灾涸伴身（v5 设计稿 R128 之后新增）：1 费罕见技能，先获得 3 层饥涸，
 * 然后在接下来的 Amount 回合内，受到的伤害减少「当前饥涸层数」点，带消耗、保留。
 * 重复打出叠加层数（Amount），每层延长 1 回合持续时间。
 * 升级使获得的饥涸 +2（3 → 5），保留前后都有。
 *
 * 实现要点：
 *   1) 减伤不固化：`DisasterCompanionPower.ModifyDamageAdditive` 每次伤害结算
 *      动态读取当前饥涸层数，因此之后获得或失去饥涸都会即时改变减伤。
 *   2) 减伤走 `DisasterCompanionPower.ModifyDamageAdditive` 返回负值；
 *      不自己监听伤害事件，避免与引擎的护甲/无实体顺序打架。
 *   3) 先加饥涸再施加 Power：打出当回合立刻生效；重复打出时 Amount 累加，
 *      由 DisasterCompanionPower 在每个玩家回合开始时倒计时；
 *   4) 即使当前饥涸为 0 也施加 Power，保留其覆盖后续获得的饥涸的能力。
 */
public class DisasterCompanion : GluttonCard
{
    public DisasterCompanion() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<FamishedPower>(3)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int gain = DynamicVars["FamishedPower"].IntValue;
        if (gain > 0) await GluttonFeed.GainFamished(ctx, Owner, gain, this);

        await PowerCmd.Apply<DisasterCompanionPower>(ctx, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["FamishedPower"].UpgradeValueBy(2m);
}

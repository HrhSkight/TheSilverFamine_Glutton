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
 * 然后本回合受到的伤害减少「当前饥涸层数」点，带消耗、保留。
 * 升级使获得的饥涸 +2（3 → 5），保留前后都有。
 *
 * 实现要点：
 *   1) 减伤在 Apply 时就把当前饥涸层数固化成 Power 的层数：
 *      饥涸本回合内再变动不会让减伤跟着变，避免"先叠饥涸再打这张卡"的取巧。
 *   2) 减伤走 `DisasterCompanionPower.ModifyDamageAdditive` 返回负值；
 *      不自己监听伤害事件，避免与引擎的护甲/无实体顺序打架。
 *   3) 先加饥涸再取层数：减伤吃得到这次获得的 3（升级 5）层；
 *   4) 饥涸为 0 时打出去等于空放，所以直接 return（不白给一个空 Power）。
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

        int reduction = GluttonFeed.Famished(Owner);
        if (reduction <= 0) return;

        await PowerCmd.Apply<DisasterCompanionPower>(ctx, Owner.Creature, reduction, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["FamishedPower"].UpgradeValueBy(2m);
}

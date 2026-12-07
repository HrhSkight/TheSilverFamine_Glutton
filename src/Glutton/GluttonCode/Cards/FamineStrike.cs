using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 荒流打击（v5 新增）：1 费普通攻击，造成 8 伤害（升级 11），
 * 然后给目标 1 层饥涸、给自己 1 层饥涸。设计稿备注「需要有打击标签」——所以带 `CardTag.Strike`。
 *
 * 实现要点：
 *   1) 是"打击"就要能被「打击」相关的原版判定识别（如 `IsBasicStrikeOrDefend` 之外的
 *      按 Tag 检索的遗物/事件），只加 `CardTag.Strike`，不带银质标签（它是荒流，不是银质）。
 *   2) 先结算伤害再上饥涸：目标可能被这一下打死，死人身上挂 Power 没意义，
 *      所以用 `play.Target` 判存活后再施加。
 *   3) 自己那份饥涸走 `GluttonFeed.GainFamished`，这样「饥涸累计/饥涸触发」的钩子都能正常吃到。
 */
public class FamineStrike : GluttonCard
{
    public FamineStrike() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
    }

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8m, ValueProp.Move),
        new PowerVar<FamishedPower>(1m),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardAttack(this, play, 1).Execute(ctx);

        if (play.Target is { IsAlive: true } target)
            await PowerCmd.Apply<FamishedPower>(ctx, target, DynamicVars["FamishedPower"].IntValue, Owner.Creature, this);

        await GluttonFeed.GainFamished(ctx, Owner, DynamicVars["FamishedPower"].IntValue, this);
    }

    /// <summary>升级：伤害 8 → 11，且给予的饥涸 1 → 2 层（v0.8 预改动 #11）。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["FamishedPower"].UpgradeValueBy(1m);
    }
}

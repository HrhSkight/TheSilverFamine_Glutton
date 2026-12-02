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

/// <summary>
/// 品尝：1 费攻击，造成 8 伤害；若你拥有饱食，失去 1 层并获得 2 点力量。
/// 所有数值都走 DynamicVar，描述里用 {Damage:diff()} / {StrengthPower:diff()} 占位，
/// 这样升级时变化的数字会被引擎高亮（原版打击、痛击同款）。
/// </summary>
public class Taste : GluttonCard
{
    public Taste() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8, ValueProp.Move),
        new PowerVar<StrengthPower>(2),
        new IntVar("SatedCost", 1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardAttack(this, play).Execute(ctx);

        var sated = Owner.Creature.GetPower<SatedPower>();
        if (sated is not { Amount: > 0 }) return;

        await PowerCmd.ModifyAmount(ctx, sated, -DynamicVars["SatedCost"].IntValue, Owner.Creature, this);
        await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, DynamicVars["StrengthPower"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

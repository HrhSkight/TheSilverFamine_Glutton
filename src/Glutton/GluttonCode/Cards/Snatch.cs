using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>夺食：2 费普通攻击。造成 8 伤害（升级 10）3 次，获得 2 层饥涸（抢来的没吃饱）。</summary>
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
        await CommonActions.CardAttack(this, play, DynamicVars["HitCount"].IntValue).Execute(ctx);
        await GluttonFeed.GainFamished(ctx, Owner, DynamicVars["FamishedPower"].IntValue, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

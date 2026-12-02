using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>小菜：0 费罕见攻击，造成 4 伤害 + 获得 1 层饱食；若本回合此前未获得过饱食则抽 1。</summary>
public class SideDish : GluttonCard
{
    public SideDish() : base(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4, ValueProp.Move),
        new PowerVar<SatedPower>(1),
        new CardsVar(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        bool gainedBefore = GluttonFeed.GainedSatedThisTurn(Owner);

        await CommonActions.CardAttack(this, play).Execute(ctx);
        await GluttonFeed.GainSated(ctx, Owner, DynamicVars["SatedPower"].IntValue, this);

        if (!gainedBefore)
            await CommonActions.Draw(this, ctx);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

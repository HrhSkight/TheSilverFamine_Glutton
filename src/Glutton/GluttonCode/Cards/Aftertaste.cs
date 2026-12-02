using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>
/// 回味：0 费稀有攻击。只有饱食 ≥ 6 才能打出；失去全部饱食，每层对全体敌人造成 6 伤害（升级 8）。
/// </summary>
public class Aftertaste : GluttonCard
{
    public Aftertaste() : base(0, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6, ValueProp.Move),
        new IntVar("RequiredSated", 6)
    ];

    protected override bool IsPlayable => Owner != null && GluttonFeed.Sated(Owner) >= DynamicVars["RequiredSated"].IntValue;

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int layers = GluttonFeed.Sated(Owner);
        if (layers <= 0) return;

        var sated = Owner.Creature.GetPower<SatedPower>();
        if (sated != null)
            await PowerCmd.ModifyAmount(ctx, sated, -layers, Owner.Creature, this);

        await CommonActions.CardAttack(this, play, hitCount: layers).Execute(ctx);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

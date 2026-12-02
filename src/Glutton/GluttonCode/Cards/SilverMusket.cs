using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>
/// 银质火铳：0 费 TOKEN 攻击，14 伤害；把手中所有「银质火铳」变化为「银质液珠」，自身消耗。
/// </summary>
public class SilverMusket : GluttonCard
{
    public SilverMusket() : base(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(14, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardAttack(this, play).Execute(ctx);

        var hand = Owner.PlayerCombatState?.Hand.Cards;
        if (hand == null) return;

        var others = hand.OfType<SilverMusket>().ToList();
        foreach (var musket in others)
        {
            var droplet = CombatState!.CreateCard<SilverDroplet>(Owner);
            await CardCmd.Transform(musket, droplet);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);
}

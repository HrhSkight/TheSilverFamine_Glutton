using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>
/// 大快朵颐：3 费稀有技能。获得 18 点格挡，消耗手中所有「佳肴」，每消耗一张获得 2 点能量。
/// 「把桌上剩下的全扫空」——把消耗堆这条轴做成一次爆发。
/// </summary>
public class Devour : GluttonCard
{
    public Devour() : base(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(18, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardBlock(this, play);

        var hand = Owner.PlayerCombatState?.Hand.Cards;
        if (hand == null) return;

        foreach (var gourmet in hand.OfType<GourmetCard>().ToList())
        {
            await CardCmd.Exhaust(ctx, gourmet);
            await PlayerCmd.GainEnergy(2, Owner);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4m);
}

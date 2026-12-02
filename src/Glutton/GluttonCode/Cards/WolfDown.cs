using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>
/// 狼吞虎咽：3 费稀有技能（设计稿 R18）。获得 18 点格挡，消耗手中所有「佳肴」，
/// 每消耗一张，下个回合获得 1 点能量。
/// </summary>
public class WolfDown : GluttonCard
{
    public WolfDown() : base(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(18, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardBlock(this, play);

        var hand = Owner.PlayerCombatState?.Hand.Cards;
        if (hand == null) return;

        int exhausted = 0;
        foreach (var gourmet in hand.OfType<GourmetCard>().ToList())
        {
            await CardCmd.Exhaust(ctx, gourmet);
            exhausted++;
        }

        // 设计稿：每消耗一张，下个回合获得 1 点能量。
        if (exhausted > 0)
            await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.EnergyNextTurnPower>(
                ctx, Owner.Creature, exhausted, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4m);
}

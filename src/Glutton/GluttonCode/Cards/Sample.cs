using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>试吃：1 费普通技能。获得 8 点格挡，将一张「芒果千层」加入你的手牌，获得虚无。</summary>
public class Sample : GluttonCard
{
    public Sample() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardBlock(this, play);

        var state = CombatState;
        if (state == null) return;

        await CardPileCmd.AddGeneratedCardToCombat(
            state.CreateCard<MangoThousandLayer>(Owner), PileType.Hand, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}

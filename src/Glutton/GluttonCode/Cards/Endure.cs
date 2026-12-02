using Glutton.Api;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/// <summary>
/// 忍耐：0 费罕见技能。选择手中 2 张牌，使其获得「保留」且费用 +1；自身消耗。
/// 代价是先付（费用变贵），收益是留到需要的时候——对应设计稿「忍耐」的原始意图。
/// </summary>
public class Endure : GluttonCard
{
    public Endure() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.None)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 2, 2)
        {
            Cancelable = true
        };

        var selected = await CardSelectCmd.FromHand(ctx, Owner, prefs, null, this);

        foreach (var card in selected)
        {
            card.AddKeyword(CardKeyword.Retain);
            card.EnergyCost.AddUntilPlayed(1);
        }
    }
}

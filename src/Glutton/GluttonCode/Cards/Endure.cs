using Glutton.Api;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/// <summary>
/// 忍耐：0 费罕见技能。使手牌中的 2 张牌获得「保留」，它们的费用 +1。
/// 自身消耗；升级**移除**消耗。代价先付（变贵），收益是留到需要的时候。
/// </summary>
public class Endure : GluttonCard
{
    public Endure() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.None)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new IntVar("SelectCount", 2),
        new IntVar("CostIncrease", 1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int count = DynamicVars["SelectCount"].IntValue;
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, count, count)
        {
            Cancelable = true
        };

        var selected = await CardSelectCmd.FromHand(ctx, Owner, prefs, null, this);

        foreach (var card in selected)
        {
            card.AddKeyword(CardKeyword.Retain);
            card.EnergyCost.AddUntilPlayed(DynamicVars["CostIncrease"].IntValue);
        }
    }

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

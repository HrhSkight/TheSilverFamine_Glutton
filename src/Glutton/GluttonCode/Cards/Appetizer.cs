using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/// <summary>
/// 前菜：0 费 TOKEN 技能。选择手中至多 3 张牌「吞食」（算一次吞食事件）。
/// 升级为「保留」。
/// </summary>
public class Appetizer : GluttonCard
{
    public Appetizer() : base(0, CardType.Skill, CardRarity.Token, TargetType.None)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("SelectCount", 3)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, DynamicVars["SelectCount"].IntValue)
        {
            Cancelable = true
        };

        var selected = await CardSelectCmd.FromHand(ctx, Owner, prefs, null, this);
        await GluttonFeed.Eat(ctx, Owner, selected, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

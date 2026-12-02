using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/// <summary>
/// 画饼充饥：0 费普通技能。本回合你受到的「饥涸」影响（-力量）无效。
/// 自身消耗；升级**移除**消耗。
/// </summary>
public class EmptyPromise : GluttonCard
{
    public EmptyPromise() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        GluttonFeed.SuppressFamishedThisTurn(Owner);
        return Task.CompletedTask;
    }

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

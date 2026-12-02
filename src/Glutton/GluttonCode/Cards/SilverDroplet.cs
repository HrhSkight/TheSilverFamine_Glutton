using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/// <summary>
/// 银质液珠：0 费 TOKEN 技能。在下个回合开始时，将一张「银质火铳」放入你的手牌；自身消耗。
/// 升级为「保留」。**这张牌没有伤害**，也不瞄准任何目标。
/// </summary>
public class SilverDroplet : GluttonCard
{
    public SilverDroplet() : base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
    {
    }

    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("MusketCount", 1)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<SilverReloadPower>(ctx, Owner.Creature,
            DynamicVars["MusketCount"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

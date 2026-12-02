using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>银质餐刀：0 费 TOKEN 攻击，对全体敌人造成 2 伤害（升级 4），抽 1。</summary>
public class SilverKnife : GluttonCard
{
    public SilverKnife() : base(0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
    {
    }

    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(2, ValueProp.Move),
        new CardsVar(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CommonActions.CardAttack(this, play).Execute(ctx);
        await CommonActions.Draw(this, ctx);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

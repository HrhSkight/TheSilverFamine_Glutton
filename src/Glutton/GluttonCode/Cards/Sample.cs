using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>
/// 试吃：1 费普通技能。获得 8 点格挡（升级 11），从三张随机「佳肴」中选一张加入手牌，它获得「虚无」。
/// 目前只实现了一张佳肴（芒果千层），所以「三选一」退化为「直接给一张」。
/// </summary>
public class Sample : GluttonCard
{
    public Sample() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(8, ValueProp.Move),
        new IntVar("Choices", 3)
    ];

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

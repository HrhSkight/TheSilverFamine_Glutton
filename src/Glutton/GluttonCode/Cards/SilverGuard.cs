using Glutton.Api;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「银质盾面」：1 费罕见技能，获得 5(8) 点格挡，
 * 在这个回合你接下来每打出一张「银质」牌就再获得 2 点格挡。
 *
 * 实现要点：
 *   1) 「本回合每次银质牌」= 一个临时能力（`SilverGuardPower`），
 *      继承 `TemporaryPower`，回合结束自动移除，不需要额外清理。
 *   2) 银质盾面自己也是银质牌；施加能力时记录来源牌与旧层数，
 *      把「接下来」严格限定为这张牌之后打出的银质牌，不把自身算进去。
 *   3) 判定用 `GluttonTags.IsSilver`：只看 CardTag.Silver，不看卡名，
 *      后续新增银质牌自动被覆盖。
 */
public class SilverGuard : GluttonCard
{
    public SilverGuard() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move), new PowerVar<Powers.SilverGuardPower>(3)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        int priorAmount = Owner.Creature.GetPower<Powers.SilverGuardPower>()?.Amount ?? 0;
        var guardPower = await PowerCmd.Apply<Powers.SilverGuardPower>(
            ctx, Owner.Creature, DynamicVars["SilverGuardPower"].IntValue, Owner.Creature, this);
        guardPower?.MarkSourcePlay(this, priorAmount);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
        DynamicVars["SilverGuardPower"].UpgradeValueBy(1m);
    }
}

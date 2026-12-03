using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「意犹未尽」：2 费罕见能力 —— 每当有「佳肴」被消耗时，抽一张牌；升级：1 费。
 * 能力本身只挂 1 层（抽 1 张），升级改的是费用而不是层数。
 */
public class LeftWanting : GluttonCard
{
    public LeftWanting() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<LeftWantingPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

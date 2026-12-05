using Glutton.Api;
using Glutton.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Glutton.Relics;

/// <summary>银质刀叉：起始遗物。战斗第一回合开始时，把 1 张「前菜」加入手牌。</summary>
public class SilverForkKnife : GluttonRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    /// <summary>v0.6.0 反馈 1：遗物提示里直接展示「前菜」的卡面。</summary>
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromCard<Appetizer>(),
    ];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner) return;
        if (Owner.PlayerCombatState is not { TurnNumber: 1 }) return;
        if (Owner.Creature.CombatState is not { } combatState) return;

        var card = combatState.CreateCard<Appetizer>(Owner);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
    }
}

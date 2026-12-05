using Glutton.Api;
using Glutton.Cards;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Glutton.Relics;

/// <summary>银质刀叉：起始遗物。战斗开始时获得 3 层饱食；第一回合开始时把 1 张「前菜」加入手牌。</summary>
public class SilverForkKnife : GluttonRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    /// <summary>v0.6.0 反馈 1：遗物提示里直接展示「前菜」的卡面。</summary>
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromCard<Appetizer>(),
    ];

    public override async Task BeforeCombatStart()
    {
        // v0.7.9 反馈①：开局 3 层饱食（用户确认这里指初始遗物「银质刀叉」，不是 TOKEN 卡「银质餐叉」）。
        // 先给饱食再加「前菜」：让「前菜」在自己的 OnPlay 里读到的饱食已经是含这 3 层的值。
        await GluttonFeed.GainSated(new BlockingPlayerChoiceContext(), Owner, 3, null);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner) return;
        if (Owner.PlayerCombatState is not { TurnNumber: 1 }) return;
        if (Owner.Creature.CombatState is not { } combatState) return;

        var card = combatState.CreateCard<Appetizer>(Owner);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
    }
}

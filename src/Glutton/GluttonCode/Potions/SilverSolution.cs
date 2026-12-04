using Glutton.Api;
using Glutton.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Potions;

/// <summary>
/// 银溶液：将「银质餐叉+」和「银质餐刀+」各三张放入你的抽牌堆，然后抽两张牌。
/// </summary>
/// <remarks>
/// 设计稿 v5「角色设定」药水第 2 条（v4 草案是"3 张餐刀进手牌"，v5 已改为各 3 张进抽牌堆 + 抽 2）。
/// 进**抽牌堆**而不是手牌：给「银枪列队 / 银质涟漪」备料，同时不占当回合手牌。
/// </remarks>
public class SilverSolution : GluttonPotion
{
    private const int Copies = 3;

    public override PotionRarity Rarity => PotionRarity.Uncommon;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.Self;

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        if (Owner.Creature?.CombatState is not { } combatState) return;

        for (int i = 0; i < Copies; i++)
        {
            await AddUpgraded<SilverFork>(choiceContext, combatState);
            await AddUpgraded<SilverKnife>(choiceContext, combatState);
        }

        await CardPileCmd.Draw(choiceContext, 2, Owner);
    }

    private async Task AddUpgraded<T>(PlayerChoiceContext ctx, ICombatState combatState) where T : CardModel
    {
        var card = combatState.CreateCard<T>(Owner);
        CardCmd.Upgrade(card);
        await CardPileCmd.Add(card, PileType.Draw);
    }
}

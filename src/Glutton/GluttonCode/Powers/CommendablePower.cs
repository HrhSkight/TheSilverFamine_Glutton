using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>
/// 「可圈可点」的延迟结算载体：下个回合开始（抽牌前）把 <see cref="NextDish"/> 的升级版放进手牌。
/// NextDish 只在战斗内有效，不参与存档；若为空（读档/异常）则退化成随机佳肴，不至于吞掉收益。
/// </summary>
public class CommendablePower : GluttonPower
{
    /// <summary>被吞食的那道菜（规范模型，不是战斗实例）。</summary>
    public CardModel? NextDish { get; set; }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool AllowNegative => false;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player) return;

        int count = Math.Max(1, Amount);
        CardModel? dish = NextDish;
        if (dish != null)
        {
            for (int i = 0; i < count; i++)
            {
                CardModel instance = combatState.CreateCard(dish, player);
                instance.UpgradeInternal(silent: true);
                instance.FinalizeUpgradeInternal();
                await CardPileCmd.AddGeneratedCardToCombat(instance, PileType.Hand, player);
            }
        }
        else
        {
            await GourmetKit.AddRandomToHand(choiceContext, player, count);
        }

        await PowerCmd.Remove(this);
    }
}

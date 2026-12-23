using BaseLib.Patches.Localization;
using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>
/// 「可圈可点」的延迟结算载体：下个回合开始（抽牌前）把每张被吞食的菜的升级版放进手牌。
/// 记录只在战斗内有效，不参与存档；若为空（读档/异常）则退化成随机佳肴，不至于吞掉收益。
/// </summary>
public class CommendablePower : GluttonPower, IAddDumbVariablesToPowerDescription
{
    private sealed class InternalData
    {
        public List<CardModel> PendingDishes { get; } = new();
    }

    protected override object? InitInternalData() => new InternalData();

    private InternalData Data => GetInternalData<InternalData>();

    /// <summary>待在下回合放入手牌的菜（规范模型，不是战斗实例）。</summary>
    public int PendingCount => Data.PendingDishes.Count;

    internal void AddPendingDish(CardModel dish) => Data.PendingDishes.Add(dish);

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool AllowNegative => false;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player) return;

        if (Data.PendingDishes.Count > 0)
        {
            foreach (CardModel dish in Data.PendingDishes)
            {
                CardModel instance = combatState.CreateCard(dish, player);
                instance.UpgradeInternal(silent: true);
                instance.FinalizeUpgradeInternal();
                await CardPileCmd.AddGeneratedCardToCombat(instance, PileType.Hand, player);
            }
        }
        else
        {
            await GourmetKit.AddRandomToHand(choiceContext, player, 1);
        }

        Data.PendingDishes.Clear();
        await PowerCmd.Remove(this);
    }

    /// <summary>
    /// Power 描述是非 smart 描述，默认只会注入 {Amount}；这里追加待放入手牌的佳肴数量，
    /// 多次打出「可圈可点」时不会互相覆盖。
    /// </summary>
    public void AddDumbVariablesToPowerDescription(LocString description)
    {
        description.Add("PendingCount", Data.PendingDishes.Count);
    }
}

using System.Linq;
using BaseLib.Patches.Localization;
using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
namespace Glutton.Powers;

/**
 * 【实现思路】
 * 「新陈代谢」的能力本体：回合开始（抽牌阶段前）若饱食 ≥ 4 层，
 * 每份新陈代谢各消耗自己的 Consume 层饱食并获得 1 点能量。
 * 能力描述通过 IAddDumbVariablesToPowerDescription 额外注入 Consume（每回合将消耗的饱食）
 * 与 Energy（将获得的能量），方便玩家在状态栏看到叠加后的实际数值。
 * 注意：这里读的是**玩家自己**的饱食，所以要先用 `player != Owner.Player` 挡住别人的回合，
 * 否则多人局会在队友回合也触发。
 */
public class MetabolismPower : GluttonPower, IAddDumbVariablesToPowerDescription
{
    private sealed class InternalData
    {
        public List<int> ConsumeCosts { get; } = new();
    }

    protected override object? InitInternalData() => new InternalData();

    private InternalData Data => GetInternalData<InternalData>();

    /// <summary>设计稿固定的触发阈值：4 层饱食。</summary>
    private const int Threshold = 4;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> RelatedCardTips => [GluttonTips.CardPreview<Cards.Metabolism>()];

    internal void AddConsume(int consume) => Data.ConsumeCosts.Add(consume);

    public void AddDumbVariablesToPowerDescription(LocString description)
    {
        description.Add("Consume", Data.ConsumeCosts.Sum());
        description.Add("Energy", Data.ConsumeCosts.Count);
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext ctx, ICombatState combatState)
    {
        // 只在自己回合触发。
        if (player != Owner.Player)
        {
            return;
        }

        // 层数不够就什么都不做。
        int sated = GluttonFeed.Sated(player);
        if (sated < Threshold)
        {
            return;
        }

        // 每份新陈代谢各自结算：花费自己的 Consume 层，各给 1 点能量。
        // 触发条件以回合开始时的饱食层数为准，避免第二份因第一份扣层而误判不触发。
        foreach (int cost in Data.ConsumeCosts)
        {
            int consume = Math.Min(cost, sated);
            if (consume <= 0)
            {
                break;
            }

            await GluttonFeed.LoseSated(ctx, player, consume, null);
            sated -= consume;
            await PlayerCmd.GainEnergy(1, player);
        }
    }
}

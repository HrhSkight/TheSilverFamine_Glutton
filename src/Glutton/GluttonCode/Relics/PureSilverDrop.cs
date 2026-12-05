using Glutton.Api;
using Glutton.Cards;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Glutton.Relics;

/// <summary>
/// 至纯银滴（先古）：战斗开始时，获得 5 层饱食，并将一张「正餐」加入你的手中。
/// </summary>
/// <remarks>
/// 设计稿 v5「角色设定」初始遗物区的第二件。是「银质刀叉 → 前菜」的升级版：
/// 入口牌从「前菜」（一次吞食事件）换成「正餐」（三张分别吞食，能触发三次吞食联动）。
/// </remarks>
public class PureSilverDrop : GluttonRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    /// <summary>v0.6.0 反馈 1：遗物提示里直接展示「正餐」的卡面。</summary>
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromCard<Dinner>(),
    ];

    public override async Task BeforeCombatStart()
    {
        var ctx = new BlockingPlayerChoiceContext();

        // v0.7.9 反馈②：3 → 5 层（用户确认这里指「至纯银滴」，不是「银质泪滴」）。
        await GluttonFeed.GainSated(ctx, Owner, 5, null);

        if (Owner.Creature?.CombatState is not { } combatState) return;

        var dinner = combatState.CreateCard<Dinner>(Owner);
        await CardPileCmd.AddGeneratedCardToCombat(dinner, PileType.Hand, Owner);
    }
}

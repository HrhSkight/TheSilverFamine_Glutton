using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Powers;

/// <summary>
/// 银质装填：内部能力，不对应设计稿上的任何一张牌。
/// 「银质液珠」用它记录「下个回合开始时给一张银质火铳」——回合开始的抽牌前触发一次后自毁。
/// 不显示给玩家（no-hover-tip、Single 堆叠），只是延迟结算的载体。
/// </summary>
public class SilverReloadPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool AllowNegative => false;

    /// <summary>回合开始、抽牌之前触发：把 Amount 张「银质火铳」塞进手牌，然后移除自身。</summary>
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player) return;

        for (int i = 0; i < Amount; i++)
            await CardPileCmd.AddGeneratedCardToCombat(
                combatState.CreateCard<Cards.SilverMusket>(player), PileType.Hand, player);

        await PowerCmd.Remove(this);
    }

    /// <summary>描述里点名了「银质火铳」，悬停时要能预览那张卡。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips => [GluttonTips.CardPreview<Cards.SilverMusket>()];
}

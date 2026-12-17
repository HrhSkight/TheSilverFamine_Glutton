using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>
/// 银质装填：内部能力，不对应设计稿上的任何一张牌。
/// 「银质液珠」用它记录「下个回合开始时给 Amount 张银质火铳」——回合开始的抽牌前触发一次后自毁。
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

        var createdMuskets = new List<CardModel>();
        for (int i = 0; i < Amount; i++)
        {
            CardModel musket = combatState.CreateCard<Cards.SilverMusket>(player);

            // v0.5.4.13：设计稿「银质液珠+」给的是「银质火铳+」。
            if (Upgraded)
            {
                CardCmd.Upgrade(musket);
            }

            await CardPileCmd.AddGeneratedCardToCombat(musket, PileType.Hand, player);
            createdMuskets.Add(musket);
        }

        // v0.5.7.2：通知环绕表现把等待装填的液滴变为这些火铳。
        GluttonVfx.NotifySilverReloadResolved(player, createdMuskets);
        await PowerCmd.Remove(this);
    }

    /// <summary>施放它的「银质液珠」是不是升级版；升级版生成「银质火铳+」。</summary>
    public bool Upgraded;

    /// <summary>描述里点名了「银质火铳」，悬停时要能预览那张卡（升级版预览升级版）。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
        [GluttonTips.CardPreview<Cards.SilverMusket>(upgrade: Upgraded)];
}

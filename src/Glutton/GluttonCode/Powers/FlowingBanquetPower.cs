using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Powers;

/// <summary>
/// 流水席：每回合开始（抽牌之前）消耗手中最左侧一张牌，然后抽 Amount 张。
/// Amount 由「流水席」的 Cards 变量传入（设计稿 2），所以调数值只需改卡牌变量。
/// 用 BeforeHandDraw 而不是 AfterPlayerTurnStart，是为了「先腾出手位再抽」，避免手牌上限挤掉抽牌。
/// </summary>
public class FlowingBanquetPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool AllowNegative => false;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player) return;

        // 取手牌最左侧一张。用 ToList 之外的最简单写法即可 —— 只消耗一张，不涉及遍历集合被改动的问题。
        var left = player.PlayerCombatState?.Hand.Cards.FirstOrDefault();

        // 消耗必须走机制层的"主动消耗"派发：直接 CardCmd.Exhaust 只会进消耗堆，
        // 不会触发「佳肴」的主动消耗效果，也不会触发「银质餐具」这类"每吞食/消耗"的联动（v0.1.0 反馈第 6 条）。
        if (left != null)
            await GluttonFeed.ActivelyConsume(choiceContext, player, [left], null);

        await CardPileCmd.Draw(choiceContext, Amount, player);
    }
}

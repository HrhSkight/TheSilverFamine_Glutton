/**
 * TheVoraciousPower（暴食者）—— 你的回合开始时，选择 Amount 张牌吞食，然后抽 Amount 张牌。
 *
 * 实现要点：
 * 1. 用 `AfterPlayerTurnStart`（手牌已抽完）而不是 `BeforeHandDraw`，否则没牌可选。
 * 2. 只在自己的回合触发：`player != Owner.Player` 直接返回（多人/敌人回合都会走这个钩子）。
 * 3. 选不到牌（手牌不足/玩家取消）也要照常抽两张 —— 设计稿把"吞食"和"抽牌"写成两段独立效果。
 * 4. 选择提示借原版的 `TO_EXHAUST`（"选择要消耗的牌"），不额外造本地化 key；
 *    对玩家来说语义就是"挑两张喂掉"。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>暴食者：每回合开局吃掉两张、补两张。</summary>
public class TheVoraciousPower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        // 探伤 H3：同上，重载后旧玩家实例已经不在本局。
        if (!GluttonGuard.IsStillInRun(player)) return;
        if (Owner?.Player is not { } owner || player != owner)
        {
            return;
        }

        int count = Math.Max(1, Amount);
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, count)
        {
            Cancelable = true,
        };

        var picked = (await CardSelectCmd.FromHand(ctx, owner, prefs, null, this)).ToList();
        if (picked.Count > 0)
        {
            // source 只能传卡牌，能力没有卡牌来源 → null（饱食/饥涸的记账不依赖来源卡）。
            await GluttonFeed.Eat(ctx, owner, picked, null);
        }

        await CardPileCmd.Draw(ctx, count, owner);
    }
}

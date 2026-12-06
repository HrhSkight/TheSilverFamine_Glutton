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
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「贪吃」（R80）：1 费普通技能（升级 0 费），**随机吞食你手中的两张牌**，消耗。
 * 它是饱食轴的"暴力喂食器"：不挑食、不看费用，纯粹把手牌换成饱食，
 * 因此升到 0 费后就是"用 1 张牌换 2 张牌的费用总和的饱食"。
 * 实现要点：
 *   1) "吞食两张"按用户口径（B1 澄清）是**一次吞食事件**，所以只调一次 GluttonFeed.Eat，
 *      两张牌的费用会相加后再给饱食；
 *   2) 随机取牌用战斗随机流，并且排除自己；
 *   3) 消耗交给 CanonicalKeywords，升级只改费用，不学"去掉消耗"；
 *   4) 手牌不足两张时有几张吃几张。
 */
public class Gluttony : GluttonCard
{
    public Gluttony() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // v0.8 预改动 #3：「随机吞食」→「选择一张牌吞食」。
        // 仍然重复 Cards 次（每次独立吞食事件：各自结算饱食、各自消化一层饥涸，「无厌贪欲」也按次触发）。
        if (!GluttonGuard.IsStillInRun(Owner))
        {
            return;
        }

        int times = DynamicVars.Cards.IntValue;

        // v0.5.3.1 反馈 3：手牌不足时能吞几张算几张，别让选牌界面卡在"必须选 2 张"。
        int handCount = Owner.PlayerCombatState?.Hand.Cards.Count(c => !ReferenceEquals(c, this)) ?? 0;
        if (handCount <= 0)
        {
            return;
        }

        // v0.5.3.0 修：原来是一次打牌里连开 times 次选牌 ——
        // ①每次都会占用一个新的 choice id（多人下容易错拍）；
        // ②`SelectionScreenPrompt` 在缺 `selectionScreenPrompt` 本地化键时直接抛异常，
        //   异常被出牌流程吞掉，玩家看到的就是"贪吃放出去什么都没发生"。
        // 现在一次选完（最少 1 张、最多 times 张），再逐张 Eat —— 每次仍是独立吞食事件。
        // 精确选 count 张：用户口径是「选择手牌中的两张牌，将它们**分别**吞食」，
        // 也就是两次独立的吞食事件（各自结算饱食、各自消化一层饥涸）。
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, Math.Min(times, handCount));
        var picked = await CardSelectCmd.FromHand(
            ctx, Owner, prefs, c => !ReferenceEquals(c, this), this);

        foreach (CardModel pick in picked)
        {
            await GluttonFeed.Eat(ctx, Owner, [pick], this);
        }
    }

    /// <summary>升级：1 费 → 0 费（设计稿 R80 的升级值）。</summary>
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    /// <summary>金边（条件已满足）：手牌里有佳肴可吞。</summary>
    protected override bool ShouldGlowGoldInternal => HandHasGourmet();
}

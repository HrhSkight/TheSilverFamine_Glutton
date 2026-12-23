using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿 v5「角色设定」：正餐 0c，选择手中至多三张牌，将它们**分别**吞食；自带「保留」，升级后吞食数量+1。
 * 注意：v5 的「正餐」这一行**没有「消耗」**（只有「前菜」有），所以这里不给 Exhaust 关键词。
 * 与「前菜」的区别就在这里：前菜是三张一起算一次吞食事件，正餐是三次独立吞食事件，
 * 所以能触发「无厌贪欲」「银质餐具」「盛宴之钟」这类按次计数的联动三次。
 * 由先古遗物「至纯银滴」在战斗开始时塞进手牌，不进角色卡池（继承 GluttonTokenCard）。
 */
public class Dinner : GluttonTokenCard
{
    public Dinner() : base(0, CardType.Skill, TargetType.None)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("SelectCount", 3)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 探伤 H3：强制重载（QuickSL 等）后旧 Player 已不在本局，继续走选牌会撞 -1 索引。
        if (!GluttonGuard.IsStillInRun(Owner)) return;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0,
            DynamicVars["SelectCount"].IntValue)
        {
            Cancelable = true
        };

        var selected = await CardSelectCmd.FromHand(ctx, Owner, prefs, null, this);

        // 逐张吞食 = 每次 Eat 一个事件（「分别吞食」）。
        foreach (var card in selected.ToList())
            await GluttonFeed.Eat(ctx, Owner, [card], this);
    }

    protected override void OnUpgrade() => DynamicVars["SelectCount"].UpgradeValueBy(1m);


    /// <summary>金边（条件已满足）：手牌里有佳肴（正餐本身不是佳肴）。</summary>
    protected override bool ShouldGlowGoldInternal => HandHasGourmet();
}

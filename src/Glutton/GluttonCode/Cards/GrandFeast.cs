using Glutton.Api;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「大宴会!」：2 费稀有技能 —— 选择手中任意张牌，把它们变成随机「佳肴」；消耗。
 * 升级：变成的是**升级过的**佳肴。
 *
 * 1) 「任意张」= CardSelectorPrefs(0, 手牌数)，并且允许取消（0 张也算打出）。
 * 2) 逐张用 CardCmd.Transform(原牌, 新实例) 替换；替换实例由 GourmetKit 现造
 *    （GetDistinctForCombat 保证同一批里不出现重复佳肴）。
 * 3) 自身带消耗：否则配合「意犹未尽」这类抽牌会把牌组变成无限佳肴。
 */
public class GrandFeast : GluttonCard
{
    public GrandFeast() : base(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 探伤 H3：强制重载（QuickSL 等）后旧 Player 已不在本局，继续走选牌会撞 -1 索引。
        if (!GluttonGuard.IsStillInRun(Owner)) return;
        int handSize = Owner.PlayerCombatState?.Hand.Cards.Count ?? 0;
        if (handSize == 0)
        {
            return;
        }

        var prefs = new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 0, handSize)
        {
            Cancelable = true
        };

        var picked = (await CardSelectCmd.FromHand(ctx, Owner, prefs, null, this)).ToList();
        foreach (var card in picked)
        {
            await GourmetKit.TransformToRandomGourmet(ctx, card, IsUpgraded);
        }
    }

    /// <summary>金边（条件已满足）：手牌里有佳肴才有素材。</summary>
    protected override bool ShouldGlowGoldInternal => HandHasGourmet();
}

using Glutton.Api;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「忍耐」（R38）：0 费罕见技能，使手牌中**至多** 2 张牌获得「保留」且费用 +1；自身消耗，
 * 升级使选择上限 +1（3 张）。代价先付（变贵），收益是留到需要的时候。
 * v0.0.1 的 bug：一打出就抛
 *   InvalidOperationException: No selection screen prompt for CARD.GLUTTON-ENDURE.
 * 原因：CardSelectCmd 需要一句提示文案，而 CardModel.SelectionScreenPrompt 在
 *   `new LocString("cards", Id.Entry + ".selectionScreenPrompt").Exists() == false` 时直接 throw。
 *   我们的卡没写这个 key，于是选牌界面还没弹出来就炸了（反馈第 3 条）。
 * 修法：在 localization/{zhs,eng}/cards.json 里补
 *   GLUTTON-ENDURE.selectionScreenPrompt —— 数据问题就用数据修，不改逻辑。
 * 实现要点：
 *   1) 选牌数上限走 SelectCount 变量（2），涨价幅走 CostIncrease 变量（1），描述里都是 {X:diff()}；
 *   2) AddUntilPlayed 只在本场战斗中生效（打完这张牌失效），符合"先付代价"的设计；
 *   3) 选牌用 (min 0, max count)，允许选 0~count 张（"至多"）；RequireManualConfirmation 会自动置位；
 *   4) 升级把 SelectCount 上限 +1。
 */
public class Endure : GluttonCard
{
    public Endure() : base(0, CardType.Skill, CardRarity.Common, TargetType.None)
    {
    }

    /// <summary>自身消耗并保留。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new IntVar("SelectCount", 2),
        new IntVar("CostIncrease", 1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 探伤 H3：强制重载（QuickSL 等）后旧 Player 已不在本局，继续走选牌会撞 -1 索引。
        if (!GluttonGuard.IsStillInRun(Owner)) return;
        int count = DynamicVars["SelectCount"].IntValue;

        // 至多选 count 张（min 0, max count）；Cancelable 让玩家可以反悔（反悔时 selected 为空集合）。
        // 注意：这里依赖 GLUTTON-ENDURE.selectionScreenPrompt 这条本地化 key，缺了会在取 prompt 时抛异常。
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 0, count)
        {
            Cancelable = true
        };

        var selected = await CardSelectCmd.FromHand(ctx, Owner, prefs, null, this);

        foreach (var card in selected)
        {
            // 「保留」：回合结束不清手牌，留到下一回合。
            // 用手牌上的牌必须走 CardCmd.ApplyKeyword（= AddKeyword + 刷新那张牌的显示），
            // 否则徽章要等下次重绘才出现，玩家会以为没生效。
            CardCmd.ApplyKeyword(card, CardKeyword.Retain);
            // 费用 +CostIncrease：AddUntilPlayed 在本场战斗内有效，打出后清除。
            card.EnergyCost.AddUntilPlayed(DynamicVars["CostIncrease"].IntValue);
        }
    }

    /// <summary>升级：至多可选择 3 张牌。</summary>
    protected override void OnUpgrade() => DynamicVars["SelectCount"].UpgradeValueBy(1m);
}

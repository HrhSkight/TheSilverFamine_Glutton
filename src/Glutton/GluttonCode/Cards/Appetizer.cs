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
 * 设计稿「前菜」：0 费、选择手中至多 3 张牌吞食、自身消耗；升级后获得「保留」。
 * 它是整条「吞食」轴的唯一常驻入口（由初始遗物「银质刀叉」在战斗开始时塞进手牌），
 * 所以不能再进角色卡池——改继承 GluttonTokenCard 后只存在于 Token 池。
 * 实现要点：
 *   1) 选牌用 CardSelectCmd.FromHand + CardSelectorPrefs(0, SelectCount)，允许取消（不选也算打出）；
 *   2) 吞食统一交给 GluttonFeed.Eat，保证「一次吞食事件」只记一次、多张牌各自结算饥涸递减；
 *   3) 张数是 DynamicVar（SelectCount），描述里写 {SelectCount:diff()}，升级时才有多余的显示变化。
 */
public class Appetizer : GluttonTokenCard
{
    public Appetizer() : base(0, CardType.Skill, TargetType.None)
    {
    }

    /// <summary>
    /// 自身消耗 + 保留：吞食完就离开牌组，避免无限循环；
    /// 基础版即带「保留」（v0.7.0 设计稿调整，原来只有升级后才给）。
    /// </summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Retain];

    /// <summary>「至多几张」也做成变量，方便以后调数值而不动描述文案。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("SelectCount", 3)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 探伤 H3：强制重载（QuickSL 等）后旧 Player 已不在本局，继续走选牌会撞 -1 索引。
        if (!GluttonGuard.IsStillInRun(Owner)) return;
        // 最少 0 张、最多 SelectCount 张；Cancelable 允许玩家反悔直接放弃。
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, DynamicVars["SelectCount"].IntValue)
        {
            Cancelable = true
        };

        // 选牌结果交给统一的吞食入口：一次调用 = 一次吞食事件，内部逐张结算。
        var selected = await CardSelectCmd.FromHand(ctx, Owner, prefs, null, this);
        await GluttonFeed.Eat(ctx, Owner, selected, this);
    }

    /// <summary>升级：可吞食张数 3 → 4（保留改为基础自带）。</summary>
    protected override void OnUpgrade() => DynamicVars["SelectCount"].UpgradeValueBy(1m);
}

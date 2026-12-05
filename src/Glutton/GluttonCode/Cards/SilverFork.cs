using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「银质餐叉」：0 费 TOKEN 技能，消耗；获得 2 格挡（升级 4），
 * 选择手牌中的一张牌吞食。
 * 它是「银质 → 饱食」的转换器：银质轴铺出来的一堆 0 费牌，除了打出去，
 * 还可以被这张餐叉吃成饱食，从而在不花能量的时候把资源搬进饱食轴。
 * 实现要点：
 *   1) 格挡与「吞食几张」都走变量（BlockVar / IntVar("SelectCount", 1)）；
 *   2) 先给格挡再选牌：即使手里没有可吞的牌，这张牌也不亏；
 *   3) 选牌用 CardSelectCmd.FromHand + CardSelectorPrefs，因此必须有
 *      `GLUTTON-SILVER_FORK.selectionScreenPrompt` 这个本地化 key（否则会抛
 *      "No selection screen prompt for ..."，v0.0.1 的「忍耐」就是这样崩的）；
 *   4) 真正"吃"的动作交给 GluttonFeed.Eat，扣层/加饱食/钩子通知都在那里统一处理。
 */
public class SilverFork : GluttonTokenCard
{
    public SilverFork() : base(0, CardType.Skill, TargetType.Self)
    {
    }

    /// <summary>消耗：被吃/被打出都直接进消耗堆，不会回到抽牌堆。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>打上「银质」标签：所有按银质结算的效果都靠它识别。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(2, ValueProp.Move),
        new IntVar("SelectCount", 1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 探伤 H3：强制重载（QuickSL 等）后旧 Player 已不在本局，继续走选牌会撞 -1 索引。
        if (!GluttonGuard.IsStillInRun(Owner)) return;
        // 记录一次银质牌打出（供「银质斩击」等成长牌读取）。

        // 第一步：先拿格挡。
        await CommonActions.CardBlock(this, play);

        // 第二步：弹出选牌界面，从手牌里挑 SelectCount 张（默认 1 张）。
        var picked = await CardSelectCmd.FromHand(ctx, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, DynamicVars["SelectCount"].IntValue), null, this);

        // 第三步：把选中的牌吞食（吃成饱食）。
        await GluttonFeed.Eat(ctx, Owner, picked, this);
    }

    /// <summary>升级：格挡 2 → 4，并获得「保留」（设计稿 TOKEN 行的升级项）。</summary>
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
        AddKeyword(CardKeyword.Retain);
    }
}

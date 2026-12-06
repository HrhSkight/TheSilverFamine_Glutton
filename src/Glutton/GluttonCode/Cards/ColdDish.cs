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
 * 设计稿「冷碟」（R79）：1 费普通技能，**选择一张手牌吞食，在下个回合抽一张牌**
 * （升级抽两张）—— 饱食轴里唯一"自己指定吃哪张"的牌，配合「无厌贪欲」可以精准喂食。
 * 实现要点：
 *   1) 选牌走 CardSelectCmd.FromHand + CardSelectorPrefs，选不到（手牌空）就跳过吞食但仍给抽牌；
 *   2) "下个回合抽牌"直接用引擎的 DrawCardsNextTurnPower，不用自己写延迟逻辑；
 *   3) 抽牌数量走 Cards 变量，所以 `{Cards:diff()}` 会随升级高亮。
 */
public class ColdDish : GluttonCard
{
    public ColdDish() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    /// <summary>v0.8 预改动 #9：额外获得 2(3) 层饱食；抽牌数固定 1（升级不再增加）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(1),
        new PowerVar<SatedPower>(1m),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 探伤 H3：强制重载（QuickSL 等）后旧 Player 已不在本局，继续走选牌会撞 -1 索引。
        if (!GluttonGuard.IsStillInRun(Owner)) return;
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 1);
        var picked = await CardSelectCmd.FromHand(ctx, Owner, prefs, null, this);
        CardModel? pick = picked.FirstOrDefault();

        if (pick is not null)
        {
            await GluttonFeed.Eat(ctx, Owner, [pick], this);
        }

        // 额外饱食（v0.8 新增）。
        await GluttonFeed.GainSated(ctx, Owner, DynamicVars["SatedPower"].IntValue, this);

        // 无论有没有吃到，都按变量给下回合的抽牌（设计与实现都按"独立的两段"处理）。
        await PowerCmd.Apply<DrawCardsNextTurnPower>(
            ctx, Owner.Creature, DynamicVars.Cards.BaseValue, Owner.Creature, this);
    }

    /// <summary>升级：饱食 1 → 2（v0.9.5 削弱；抽牌数不再随升级变化）。</summary>
    protected override void OnUpgrade() => DynamicVars["SatedPower"].UpgradeValueBy(1m);

    /// <summary>金边（条件已满足）：手牌里有佳肴可吞。</summary>
    protected override bool ShouldGlowGoldInternal => HandHasGourmet();
}

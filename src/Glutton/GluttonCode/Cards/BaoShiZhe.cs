/**
 * 暴食者 —— 设计稿 v5：1 费稀有**能力**，打出后结束你的回合；
 * 在你的回合开始时，选择两张牌吞食，然后抽两张牌。升级：固有。
 *
 * 实现要点：
 * 1. "结束你的回合"照抄原版「虚空形态」（`VoidForm.cs:26`）：`PlayerCmd.EndTurn(Owner, canBackOut: false)`。
 *    先挂能力再结束回合，否则能力会被这一回合的结束流程吃掉。
 * 2. "回合开始时选择"放在 `AfterPlayerTurnStart`（`AbstractModel.cs:1370`）而不是 `BeforeHandDraw`：
 *    前者在手牌抽完之后，才能从刚抽到的牌里挑；后者执行时手牌还是空的。
 * 3. 选牌复用手牌选择器，`source` 传能力自身（`AbstractModel`）即可，与原版一致。
 * 4. 吞食用 `GluttonFeed.Eat`（会正确处理饱食、饥涸抵扣、佳肴的主动消耗），不是裸 `CardCmd.Exhaust`。
 */

using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>暴食者：每回合开头先吃两口再抽两张，代价是打出当回合立刻结束。</summary>
public class BaoShiZhe : GluttonCard
{
    public BaoShiZhe() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 能力是 Single 层数（不会叠加），所以不声明 PowerVar。
        await PowerCmd.Apply<BaoShiZhePower>(ctx, Owner.Creature, 1m, Owner.Creature, this);

        // 与原版「虚空形态」同款：能力挂上之后再结束回合。
        PlayerCmd.EndTurn(Owner, canBackOut: false);
    }

    /// <summary>升级：固有（设计稿升级列）。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

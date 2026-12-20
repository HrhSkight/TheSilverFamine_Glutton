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
 * 4. 吞食用 `GluttonFeed.Eat`（会正确处理饱食、饥涸消化、佳肴的主动消耗），不是裸 `CardCmd.Exhaust`。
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

/// <summary>
/// 暴食者（v0.5.3 反馈第 9 条重做）：先古卡，1(0) 费、固有。
    /// 打出后获得能力，此后每回合开始时选择两张牌吞食、再抽两张。
    /// 能力的 Amount 表示吞食/抽牌张数，基础值为 2。
/// </summary>
public class TheVoracious : GluttonCard
{
    public TheVoracious() : base(1, CardType.Power, CardRarity.Ancient, TargetType.Self)
    {
    }

    /// <summary>稀有度为先古（与「禁忌魔典」同档）。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Innate];

    protected override IEnumerable<DynamicVar> CanonicalVars => [];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 能力是 Single 层数（不会叠加）；Amount 就是吞食/抽牌张数（基础 2），供描述占位符使用。
        await PowerCmd.Apply<TheVoraciousPower>(ctx, Owner.Creature, 2m, Owner.Creature, this);
    }

    /// <summary>升级：费用 1 → 0（固有是天生的，不再由升级添加）。</summary>
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

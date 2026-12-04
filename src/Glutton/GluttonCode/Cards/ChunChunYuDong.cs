/**
 * 蠢蠢欲动 —— 设计稿 v5：2 费稀有**能力**，每当你生成两张牌，抽一张牌；升级：固有。
 *
 * 实现要点：
 * 1. "生成牌"用引擎钩子 `AfterCardGeneratedForCombat(card, creator)`（`AbstractModel.cs:484`），
 *    它正好对应原版"把一张新牌加进战斗"的所有路径（造牌进手/进弃牌堆/变异产出等）。
 * 2. 只认 `creator` 是本玩家的牌：否则敌人召唤给玩家的状态牌、队友生成的牌都会算进来（多人下会乱）。
 * 3. 计数放在能力自己身上（`Amount` 不用，另开字段），每抽满 2 张清零重计；
 *    抽牌用 `CardPileCmd.Draw`，与「催菜」同一入口，能正常触发"抽到牌"的后续钩子。
 * 4. 这个钩子没有 `PlayerChoiceContext` 参数，只能用 `BlockingPlayerChoiceContext`（与原版同类钩子一致）。
 */

using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>蠢蠢欲动：造牌造到手软，每两张换一张抽牌。</summary>
public class ChunChunYuDong : GluttonCard
{
    public ChunChunYuDong() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<ChunChunYuDongPower>(1m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<ChunChunYuDongPower>(
            ctx, Owner.Creature, DynamicVars["ChunChunYuDongPower"].IntValue, Owner.Creature, this);
    }

    /// <summary>升级：固有（设计稿升级列）。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

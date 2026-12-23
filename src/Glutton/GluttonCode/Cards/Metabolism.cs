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
 * 设计稿「新陈代谢」（R52）：1 费罕见能力，**在你的回合开始时，若你有 5 层或以上饱食，
 * 消耗 1 层并抽 1 张牌**（升级抽 2 张）—— 它是饱食轴的"自动兑现"：
 * 把攒着没用的饱食换成手牌，鼓励"先囤后抽"的节奏。
 * 实现要点：
 *   1) 回合开始的判定放在能力的 BeforeHandDraw（引擎在抽牌阶段前派发），
 *      与原版 CreativeAiPower 同一时机；
 *   2) 层数阈值写死 5（设计稿固定值），抽牌数量作为能力的 Amount，升级只改 Amount；
 *   3) 扣层用 PowerCmd.ModifyAmount，走同一套 Power 增减流程，UI 会同步刷新。
 */
public class Metabolism : GluttonCard
{
    public Metabolism() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Consume", 2m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var power = await PowerCmd.Apply<MetabolismPower>(
            ctx, Owner.Creature, 1, Owner.Creature, this);
        power?.AddConsume(DynamicVars["Consume"].IntValue);
    }

    /// <summary>升级：抽 1 → 2 张（设计稿 R52 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars["Consume"].UpgradeValueBy(-1m);
}

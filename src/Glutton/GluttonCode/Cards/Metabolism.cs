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
 * 设计稿「新陈代谢」（R52）：1 费罕见能力；在你的回合开始时，若你有 4 层或以上饱食，
 * 每份新陈代谢消耗自己的 Consume 层饱食并获得 1 点能量（未升级消耗 2 层，升级消耗 1 层）。
 * 它是饱食轴的"自动兑现"：把攒着没用的饱食换成能量。
 * 实现要点：
 *   1) 回合开始的判定放在能力的 BeforeHandDraw（引擎在抽牌阶段前派发），
 *      与原版 CreativeAiPower 同一时机；
 *   2) 阈值写死 4（设计稿固定值），每份牌的 Consume 值通过能力内部列表独立记录；
 *   3) 升级只把 Consume 降低 1（2 → 1），每份仍各给 1 点能量；
 *   4) 能力提示的两个变量由 MetabolismPower 动态注入；扣层走 GluttonFeed.LoseSated。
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

    /// <summary>升级：消耗 2 → 1 层饱食（设计稿 R52 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars["Consume"].UpgradeValueBy(-1m);
}

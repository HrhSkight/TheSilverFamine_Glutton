/**
 * SilverWaltz（银之圆舞）—— 设计稿 R20：7 费攻击（稀有），造成 33 点伤害（升级 44）。
 * 本场战斗中你每打出一张「银质」牌，这张牌的费用就 -1。
 *
 * 实现思路：
 * 1. 动态费用**不改**卡的 `EnergyCost` 实例，而是重写 AbstractModel 的
 *    `TryModifyEnergyCostInCombat(card, originalCost, out modifiedCost)` ——
 *    这是引擎每次算"这张牌现在要几费"时都会问的钩子，原版 Coda（每点旋律 -2 费）就是这么做的。
 *    好处：不用在回合结束时维护/恢复费用，离开战斗后自动失效。
 * 2. 只对"自己"生效：先判 card != this 就返回 false（否则会给全手牌减费）。
 * 3. 减到 0 为止（原版 Coda 也是 Math.Max(0m, ...)），不会出现负费。
 * 4. 张数用 GluttonFeed.SilverPlayedThisCombat：键里带 PlayerCombatState，换战斗自动归零。
 * 5. 银质牌打出时这张牌还在手里，所以"本场第 N 张"的口径就是已打出的张数，不含自己。
 */

using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>银之圆舞：越铺银质牌越便宜的大伤害。</summary>
public class SilverWaltz : GluttonCard
{
    public SilverWaltz() : base(7, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>基础 33 点伤害，升级 44 点。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(33m, ValueProp.Move)];

    /// <summary>
    /// 每次引擎询问"这张牌现在几费"时被调用：本场每张已打出的银质牌减 1 费。
    /// </summary>
    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        // 先给出"未修改"的默认值，下面若条件不满足就直接返回 false。
        modifiedCost = originalCost;

        // 只处理自己：否则会把全手牌都变成廉价牌。
        if (card != this)
            return false;

        // 已经 0 费就没必要再报"我改了"，避免无意义的 UI 刷新。
        if (originalCost <= 0m)
            return false;

        int played = GluttonFeed.SilverPlayedThisCombat(Owner);
        if (played <= 0)
            return false;

        // 最多减到 0 费。
        modifiedCost = Math.Max(0m, originalCost - played);
        return true;
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 本牌也是银质牌：先记一笔，供后续的银质斩击 / 银弹倾泻 / 另一张圆舞读。
        GluttonFeed.NoteSilverPlayed(Owner);

        await CommonActions.CardAttack(this, play).Execute(ctx);
    }

    /// <summary>升级：33 → 44 点伤害。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(11m);
}

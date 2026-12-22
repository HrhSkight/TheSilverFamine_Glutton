using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「回味」（R13）：0 费稀有攻击，只有饱食 ≥ 6 才可打出；
 * 失去全部饱食，每失去一层对所有敌人造成 6 伤害一次（升级 8）。
 * 它是「饱食轴」的终结技：把攒了一整轮的饱食一次性转成伤害，
 * 所以门槛（6 层）与转化率（每层 6 伤）都必须能被看见、被变量化。
 * 实现要点：
 *   1) 门槛走 IntVar("RequiredSated", 6)，用 IsPlayable 覆写实现"不可打出"而非"打出后无事发生"
 *      （原版 Clash / Grand Finale 就是这么做的：卡面变灰并给出原因）；
 *   2) 伤害次数 = 当前饱食层数，用 CardAttack(..., hitCount: layers) 一次结算，
 *      而不是循环里逐次调用命令（少一堆动画排队与协程嵌套）；
 *   3) 先把饱食清零再打伤害：避免打完伤害时饱食还在、被其它钩子二次读取；
 *   4) UpgradeValueBy(2) 只改每层伤害（6 → 8），不改门槛。
 */
public class Aftertaste : GluttonCard
{
    public Aftertaste() : base(0, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6, ValueProp.Move),
        new IntVar("RequiredSated", 6)
    ];

    /// <summary>
    /// 可打出条件：饱食层数 ≥ RequiredSated。
    /// 返回 false 时引擎会把卡面变灰并显示原因（不可打出），不会消耗费用。
    /// </summary>
    protected override bool IsPlayable => Owner != null && GluttonFeed.Sated(Owner) >= DynamicVars["RequiredSated"].IntValue;

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：读出当前饱食层数——它既是"打几次"，也是"要扣掉多少层"。
        int layers = GluttonFeed.Sated(Owner);
        if (layers <= 0) return;

        // 第二步：把饱食一次性清空（层数取负）。引擎不会为自定义 Power 的层数变化
        // 自动广播本 mod 的 OnSatedChanged，所以扣完必须显式通知，否则「吸收」等监听者会漏算。
        var sated = Owner.Creature.GetPower<SatedPower>();
        if (sated != null)
        {
            await PowerCmd.ModifyAmount(ctx, sated, -layers, Owner.Creature, this);
            await GluttonFeed.NotifySatedChanged(ctx, Owner, -layers);
        }

        // 第三步：按层数打 N 次，每次伤害取 Damage 变量（默认 6，升级后 8）。
        await CommonActions.CardAttack(this, play, hitCount: layers).Execute(ctx);
    }

    /// <summary>升级：每层伤害 6 → 8（设计稿 R13 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);

    /// <summary>金边（条件已满足）：饱食够时才打得出。</summary>
    protected override bool ShouldGlowGoldInternal => IsPlayable;
}

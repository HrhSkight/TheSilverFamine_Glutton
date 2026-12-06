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
 * 设计稿「失态」（R47）：1 费罕见技能，获得 2 层饥涸（升级 1 层），**随机吞食手中的 3 张牌**。
 * 它是"以吃养饥"的极端牌：先吃出饥涸，再靠大量吞食把饥涸抵掉（饥涸 ≥1 时吞食只扣饥涸），
 * 所以它的真实收益取决于你手里有多少废牌。
 * 实现要点：
 *   1) 先加饥涸再吞食 —— 顺序决定吞食时是"扣饥涸"还是"给饱食"，这是设计意图；
 *   2) 3 张牌是一次吞食事件（费用相加后结算），不是三次；
 *   3) 升级把饥涸降为 1 层（UpgradeValueBy 负数），不改吞食数量。
 */
public class Unseemly : GluttonCard
{
    public Unseemly() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<FamishedPower>(2),
        new CardsVar(3)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：先给饥涸，这样接下来的吞食会去扣饥涸而不是加饱食。
        await GluttonFeed.GainFamished(ctx, Owner, DynamicVars["FamishedPower"].IntValue, this);

        // 第二步（v0.5 预改动 #1）：**随机吞食一张牌，重复 N 次**（N = Cards 变量，默认 3）。
        // 关键差异：拆成 N 次独立吞食后，每次都会各自获得饱食并消化一层饥涸
        //（有饥涸时每吃一张掉一层），「无厌贪欲」也会按次触发 N 次。
        int times = DynamicVars.Cards.IntValue;
        for (int i = 0; i < times; i++)
        {
            var hand = Owner.PlayerCombatState?.Hand;
            if (hand is null)
            {
                return;
            }

            var pool = hand.Cards.Where(c => !ReferenceEquals(c, this)).ToList();
            CardModel? pick = GluttonFeed.Pick(Owner, pool);
            if (pick is null)
            {
                return;
            }

            await GluttonFeed.Eat(ctx, Owner, [pick], this);
        }
    }

    /// <summary>升级：饥涸 2 → 1 层（设计稿 R47 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars["FamishedPower"].UpgradeValueBy(-1m);
}

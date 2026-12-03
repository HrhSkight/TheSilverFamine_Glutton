using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「狼吞虎咽」（R18）：3 费稀有技能，获得 18 格挡（升级 22），
 * 消耗你手中的所有「佳肴」，你每消耗一张，在下个回合获得 1 点能量。
 * 它是「佳肴轴」的兑现点：佳肴平时被囤在手里（有的还带保留），
 * 这张牌把它们一次性吃掉换成格挡 + 下回合的能量，形成"这回合防守、下回合爆发"的节奏。
 * 实现要点：
 *   1) 格挡走 BlockVar(18)，每张佳肴给的能量走 IntVar("EnergyPerCard", 1)，升级只加格挡；
 *   2) 先给格挡再消耗：保证即使手牌里没有佳肴，这张牌本身也不亏（就是一发大格挡）；
 *   3) 遍历前先 ToList()：CardCmd.Exhaust 会从手牌集合里移除元素，直接遍历原集合会抛异常；
 *   4) 下回合能量用原版的 EnergyNextTurnPower，避免自己造延迟结算；
 *      总能量 = 佳肴张数 × EnergyPerCard，而不是写死 1。
 */
public class WolfDown : GluttonCard
{
    public WolfDown() : base(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(18, ValueProp.Move),
        new IntVar("EnergyPerCard", 1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：先拿格挡（Block 变量，默认 18 / 升级 22）。
        await CommonActions.CardBlock(this, play);

        // 第二步：取手牌；拿不到（战斗已结束等）就直接返回。
        var hand = Owner.PlayerCombatState?.Hand.Cards;
        if (hand == null) return;

        // 第三步：把手里的佳肴一张张消耗掉，并计数。
        // ToList() 是必须的：遍历过程中牌会被移出手牌。
        // 用统一的 ActivelyConsume：消耗 + 派发每张佳肴的"主动消耗"效果，
        // 否则狼吞虎咽只会把它们丢进消耗堆而不触发效果（v0.0.4 反馈第 5 条）。
        List<GourmetCard> gourmets = hand.OfType<GourmetCard>().ToList();
        int exhausted = gourmets.Count;
        await GluttonFeed.ActivelyConsume(ctx, Owner, gourmets, this);

        // 第四步：按"张数 × 每张能量"给下回合的能量（EnergyNextTurnPower 在下一回合抽牌时兑现）。
        if (exhausted > 0)
            await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.EnergyNextTurnPower>(
                ctx, Owner.Creature, exhausted * DynamicVars["EnergyPerCard"].IntValue, Owner.Creature, this);
    }

    /// <summary>升级：格挡 18 → 22（设计稿 R18 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4m);
}

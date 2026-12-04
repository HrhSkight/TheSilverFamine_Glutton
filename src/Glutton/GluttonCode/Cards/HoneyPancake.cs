using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「蜂蜜松饼」：3 费 TOKEN 佳肴，消耗；主动消耗时获得 12 格挡（升级 18），
 * 且"你的格挡在这个回合结束时不会被移除"。
 *
 * 实现要点：
 *   1) 格挡走 `BlockVar`，这样「灵巧」等附魔与力量类修正都能吃到（v0.3.2 反馈的教训）；
 *   2) "格挡不被移除"直接用原版 `BlurPower`：它的语义就是"下次清空格挡时不生效"，
 *      并在玩家侧回合开始时自减一层。自己写一份只会多一个和原版不一致的分支；
 *   3) 被吞食时 `play` 为 null，所以走 `CreatureCmd.GainBlock(creature, var, play)` 的重载，
 *      不要用需要 CardPlay 的 `CommonActions.CardBlock`。
 */
public class HoneyPancake : GourmetCard
{
    public HoneyPancake() : base(3, CardType.Skill, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(12, ValueProp.Move)];

    public override async Task OnActivelyConsumed(PlayerChoiceContext ctx, CardPlay? play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await PowerCmd.Apply<BlurPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    /// <summary>升级：格挡 12 → 18（设计稿升级列）。</summary>
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(6m);
}

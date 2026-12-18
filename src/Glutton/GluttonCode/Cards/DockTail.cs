using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using Glutton.Powers;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「断尾」：1 费稀有**能力**，每当你损失生命值时，优先损失饱食层数而非生命值；
 * 升级后获得 5 层饱食。
 *
 * 实现要点：
 *   1) 核心是能力 `DockTailPower` 覆写 `ModifyHpLostBeforeOsty`：在"真正扣血之前"
 *      把伤害折算成饱食消耗，剩下的才落到生命上。（该钩子的参数里有 target/amount/props/来源）
 *   2) 扣饱食不能在同步钩子里 await，所以先记账，在紧随其后的
 *      `AfterModifyingHpLostBeforeOsty()`（无参、async）里统一结算。
 *   3) 饱食可以为负（`SatedPower.AllowNegative`），但这里只消耗**正数**层数：
 *      不能让"断尾"把玩家推进负数（那是「鉴赏」的代价，不是防御手段的代价）。
 *   4) 升级把获得的饱食从 3 层提高到 5 层。
 */
public class DockTail : GluttonCard
{
    public DockTail() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<SatedPower>(3m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<Powers.DockTailPower>(ctx, Owner.Creature, 1, Owner.Creature, this);

        // v0.5.4.3 反馈 8：额外获得 3 层饱食。
        await Mechanics.GluttonFeed.GainSated(ctx, Owner, DynamicVars["SatedPower"].IntValue, this);
    }

    protected override void OnUpgrade() => DynamicVars["SatedPower"].UpgradeValueBy(2m);
}

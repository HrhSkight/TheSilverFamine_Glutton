using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「烘焙」：1 费罕见技能 —— 在下个回合开始时，将 2 张随机「佳肴」加入手牌；升级：3 张。
 *
 * 延迟结算没有用"手牌里留个标记"，而是挂一个内部能力 BakePower：
 * 它只在 BeforeHandDraw（回合开始、抽牌之前）触发一次，把 Amount 张佳肴塞进手牌后自毁。
 * 这套写法与「银质装填」(SilverReloadPower) 完全一致，好处是不怕玩家中途退出/读档把状态搞乱。
 */
public class Bake : GluttonCard
{
    public Bake() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Count", 2m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<BakePower>(
            ctx,
            Owner.Creature,
            DynamicVars["Count"].IntValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade() => DynamicVars["Count"].UpgradeValueBy(1m);
}

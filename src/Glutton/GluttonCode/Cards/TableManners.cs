using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「餐桌礼仪」：2 费普通技能，获得 14 格挡，
 * 并将一张「银质餐叉」加入你的手牌（升级后加入升级过的餐叉）。
 * 它是银质轴的「防守 + 铺场」二合一：一边挡住这一回合的伤害，
 * 一边把一张能把别的手牌吃成饱食的餐叉塞进手里。
 * 实现要点：
 *   1) 格挡走 BlockVar(14)，升级只把"餐叉要不要已升级"从 false 变 true，
 *      所以升级项用一个 bool 字段表达，而不是再加一个数值变量；
 *   2) 造牌用 CombatState.CreateCard<T> + CardPileCmd.AddGeneratedCardToCombat，
 *      这是本项目里已跑通的"凭空造一张牌"写法（见「试吃」）；
 *   3) 升级过的实例需要在入堆前调用 Upgrade()，否则进手牌还是未升级版本。
 */
public class TableManners : GluttonCard
{
    public TableManners() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(14, ValueProp.Move)];

    /// <summary>v0.2.1 关联卡牌：本牌会造出的「银质餐叉」（升级态跟着本牌走）。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<SilverFork>(_forkUpgraded),
    ];

    /// <summary>升级后造出来的餐叉应该是升级过的。</summary>
    private bool _forkUpgraded;

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：先拿格挡（Block 变量，14 点）。
        await CommonActions.CardBlock(this, play);

        // 第二步：造一张银质餐叉，升级态由 _forkUpgraded 决定。
        var state = Owner.Creature.CombatState;
        if (state == null) return;

        var fork = state.CreateCard<SilverFork>(Owner);
        // 升级态：用引擎的 CardCmd.Upgrade（会走完整的升级流程与数值高亮）。
        if (_forkUpgraded)
            CardCmd.Upgrade(fork);

        // 第三步：放进手牌。
        await CardPileCmd.AddGeneratedCardToCombat(fork, PileType.Hand, Owner);
    }

    /// <summary>升级：造出来的餐叉变为已升级版本（设计稿值）。</summary>
    protected override void OnUpgrade() => _forkUpgraded = true;
}

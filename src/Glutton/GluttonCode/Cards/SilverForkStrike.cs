using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「银叉打击」：1 费普通攻击，造成 9 伤害（升级 13），
 * 然后从抽牌堆里挑一张牌放进手牌。
 * 它是银质轴里唯一的「检索」：0 费银质牌经常被埋在抽牌堆里，
 * 用它把银质餐刀/火铳抽到手上，才能接上后面的连打。
 * 实现要点：
 *   1) 只有伤害真正打出去了才给检索（先 attack 再选牌），避免"打空也赚一张"；
 *   2) 检索用 CardSelectCmd.FromCombatPile 指向 PileType.Draw，取 1 张；
 *      这条路径同样依赖 `selectionScreenPrompt` 本地化 key；
 *   3) 抽牌堆为空时 FromCombatPile 返回空集合，不额外判断也不会崩。
 */
public class SilverForkStrike : GluttonCard
{
    public SilverForkStrike() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
    }

    /// <summary>打上「银质」标签：所有按银质结算的效果都靠它识别。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver, CardTag.Strike];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 记录一次银质牌打出。

        // 第一步：结算单体伤害。
        await CommonActions.CardAttack(this, play).Execute(ctx);

        // 第二步：从抽牌堆挑 1 张牌入手（检索银质铺场件）。
        // 说明：FromCombatPile 的参数顺序是 (上下文, 牌堆, 玩家, 选项, 过滤函数)，
        // 抽牌堆从 PlayerCombatState.DrawPile 取。
        var combatState = Owner.PlayerCombatState;
        if (combatState != null)
        {
            IEnumerable<CardModel> picked = await CardSelectCmd.FromCombatPile(
                ctx, combatState.DrawPile, Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 1));
            foreach (CardModel card in picked)
            {
                // 选中的牌直接进手牌。
                await CardPileCmd.Add(card, PileType.Hand, clonedBy: this);
            }
        }
    }

    /// <summary>升级：伤害 9 → 13（设计稿值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);

    /// <summary>金边（条件已满足）：抽牌堆还有牌。</summary>
    protected override bool ShouldGlowGoldInternal => DrawPileHasCards();
}

using BaseLib.Utils;
using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「餐前准备」：1 费普通技能，消耗；
 * 将 2 张「银质餐刀」加入你的手牌（升级 3 张）。
 * 它是银质轴最直接的「起爆器」：一张牌直接铺 2~3 张 0 费银质牌，
 * 后面接「银质斩击」「银质涟漪」就能立刻吃到成长。
 * 实现要点：
 *   1) 张数走 IntVar("Knives", 2)，升级 +1，描述与代码同源；
 *   2) 循环造牌，每张都走 CreateCard + AddGeneratedCardToCombat 的标准路径；
 *   3) 自身「消耗」，避免反复铺场把池子撑爆。
 */
public class PrepBeforeDinner : GluttonCard
{
    public PrepBeforeDinner() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
    }

    /// <summary>消耗：这张牌只用来起爆一次。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Knives", 2)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var state = Owner.Creature.CombatState;
        if (state == null) return;

        // 按 Knives 变量造牌（默认 2 张，升级后 3 张）。
        for (int i = 0; i < DynamicVars["Knives"].IntValue; i++)
        {
            var knife = state.CreateCard<SilverKnife>(Owner);
            await CardPileCmd.AddGeneratedCardToCombat(knife, PileType.Hand, Owner);
        }
    }

    /// <summary>升级：餐刀 2 张 → 3 张（设计稿值）。</summary>
    protected override void OnUpgrade() => DynamicVars["Knives"].UpgradeValueBy(1m);
}

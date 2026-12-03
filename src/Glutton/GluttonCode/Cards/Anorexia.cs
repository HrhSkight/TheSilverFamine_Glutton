using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「厌食症」：1 费罕见技能；在这个回合内你**无法获得饱食**，
 * 但在这个回合内每当你获得饥涸，就获得 2 点力量（升级后获得「保留」）。
 *
 * 这是"绝食换力量"的爆发放大器：先把它拍下去，再用「失态」「夺食」「罪与罚」
 * 之类一次性堆饥涸的牌，把每层饥涸都换成力量 —— 代价是本回合彻底吃不到饱食。
 *
 * 实现要点：
 *   1) 封锁走 GluttonFeed.GainSated：在源头把"获得饱食"变成空操作，
 *      所有产粮卡、佳肴、能力的路径一起被封，不需要逐张卡判断；
 *   2) 加力量挂在 GluttonFeed.GainFamished 上，层数写进机制层的"本回合"表；
 *   3) 两者都用 (玩家, 战斗状态, 回合号) 做作用域，换回合自动失效。
 */
public class Anorexia : GluttonCard
{
    public Anorexia() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(2m)];

    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        GluttonFeed.BlockSatedGainThisTurn(Owner);
        GluttonFeed.GainStrengthOnFamishedThisTurn(Owner, DynamicVars["StrengthPower"].IntValue);
        return Task.CompletedTask;
    }

    /// <summary>升级：获得「保留」。</summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

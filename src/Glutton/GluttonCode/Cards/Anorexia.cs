using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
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
 *   2) 加敏捷挂在 GluttonFeed.GainFamished 上，且按 **层数** 结算
 *      （能力层数 = 每层给多少敏捷，本次获得 N 层就给 N×层数）；
 *   3) 状态用可见能力 AnorexiaPower 承载（v0.3.3）：玩家能在状态栏看到它，
 *      回合结束时由 TemporaryPower 自行移除。
 */
public class Anorexia : GluttonCard
{
    public Anorexia() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<DexterityPower>(1m)];

    /// <summary>v0.6.0：设计稿改为「获得敏捷」并带「消耗」。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 能力层数 = 每获得 1 层饥涸换多少力量。
        await PowerCmd.Apply<AnorexiaPower>(ctx, Owner.Creature,
            DynamicVars["DexterityPower"].IntValue, Owner.Creature, this);
    }

    /// <summary>升级：每层饥涸获得的敏捷 1 → 2。</summary>
    protected override void OnUpgrade() => DynamicVars["DexterityPower"].UpgradeValueBy(1m);
}

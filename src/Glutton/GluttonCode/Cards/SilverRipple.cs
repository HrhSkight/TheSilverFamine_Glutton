/**
 * SilverRipple（银质涟漪）—— 设计稿 R135：1 费能力（罕见），每当你打出一张「银质」牌，
 * 对所有敌人造成 3 点伤害（升级 4）。
 *
 * 实现思路：
 * 1. 卡牌本体只负责挂能力，并把「每次触发打多少」作为 Amount 传进去。
 * 2. 触发逻辑在 SilverRipplePower.AfterCardPlayed：用 CardTag 判"是不是银质牌"，
 *    以后新增银质牌自动纳入，不需要回来改这张卡或那个 Power。
 * 3. 关于"自己触发自己"（用户反馈 #6 与 v0.1.2 的 #补充bug 合起来看）：
 *    - 打出的**第一张**涟漪本身不该立刻溅射（否则这张牌等于白送一次群体伤害）；
 *    - 但之后打出的涟漪**应该**触发已经挂着的那层涟漪。
 *    做法：只在"能力第一次被创建"时把本牌记进 SuppressNextPlay，让紧接着的那一次
 *    AfterCardPlayed 空转一次；再次打出涟漪时能力已存在，就不再抑制 —— 于是能互相触发。
 * 4. 升级只改 RippleDamage 变量（3 → 4）。
 */

using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>银质涟漪：银质牌的群体溅射。</summary>
public class SilverRipple : GluttonCard
{
    public SilverRipple() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>每次触发对全体造成 2 点伤害，升级 3 点。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("RippleDamage", 3m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：先看这一层涟漪是不是"刚建出来的"。已存在说明是第 2 张及以后，
        // 那种情况下不该压制自己（要让同类涟漪能互相触发）。
        bool firstRipple = Owner.Creature.GetPower<SilverRipplePower>() == null;

        // 第二步：挂能力，Amount = 每次溅射伤害。
        await PowerCmd.Apply<SilverRipplePower>(
            ctx, Owner.Creature, DynamicVars["RippleDamage"].IntValue, Owner.Creature, this);

        // 第三步：只有"第一张"才登记抑制，吞掉它自己那一次 AfterCardPlayed。
        if (firstRipple && Owner.Creature.GetPower<SilverRipplePower>() is { } ripple)
            ripple.SuppressNextPlay = this;
    }

    /// <summary>升级：每次 2 → 3。</summary>
    protected override void OnUpgrade() => DynamicVars["RippleDamage"].UpgradeValueBy(1m);
}

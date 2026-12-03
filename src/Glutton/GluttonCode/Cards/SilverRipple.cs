/**
 * SilverRipple（银质涟漪）—— 设计稿 R135：1 费能力（罕见），每当你打出一张「银质」牌，
 * 对所有敌人造成 2 点伤害（升级 3）。
 *
 * 实现思路：
 * 1. 卡牌本体只负责挂能力，并把「每次触发打多少」作为 Amount 传进去。
 * 2. 触发逻辑在 SilverRipplePower.AfterCardPlayed：用 CardTag 判"是不是银质牌"，
 *    以后新增银质牌自动纳入，不需要回来改这张卡或那个 Power。
 * 3. 升级只改 RippleDamage 变量（2 → 3）。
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
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("RippleDamage", 2m)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 把每次伤害作为 Amount 挂上能力。
        await PowerCmd.Apply<SilverRipplePower>(
            ctx, Owner.Creature, DynamicVars["RippleDamage"].IntValue, Owner.Creature, this);

        // 回填"来源牌"，让能力知道自己不该在自己这一下触发（见 SilverRipplePower.SourceCard）。
        if (Owner.Creature.GetPower<SilverRipplePower>() is { } ripple)
            ripple.SourceCard = this;
    }

    /// <summary>升级：每次 2 → 3。</summary>
    protected override void OnUpgrade() => DynamicVars["RippleDamage"].UpgradeValueBy(1m);
}

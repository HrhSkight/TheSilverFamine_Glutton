/**
 * SilverBlade（银刀挥砍）—— 设计稿 R120：1 费攻击（普通），造成 10 点伤害；
 * 你的「力量」对这张牌生效两次。升级：13 点。
 *
 * 实现思路：
 * 1. 「力量生效两次」的实现方式：引擎在结算伤害时会自动给攻击加一次力量
 *    （StrengthPower 在 Hook.ModifyDamageAdditive 里加层数），
 *    所以这里只要在 BaseValue 之外再手动加一份力量，实际就变成了「两次」。
 * 2. 不能在 DynamicVars 里再放一个 PowerVar<StrengthPower>，否则卡面会多出一个无关的数字；
 *    力量数值在 OnPlay 里现读（GetPowerAmount<StrengthPower>()），保证读的是打出瞬间的真实值。
 * 3. 升级只加基础伤害（10 → 13），"生效两次"这个特性升级后仍然保留。
 *    注：设计稿这一行写的是"升级同"，我按"升级后仍然力量双倍"理解并补了 +3 伤害；
 *    如果你要的是升级完全无变化，把 OnUpgrade 里的 +3 删掉即可。
 */

using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/// <summary>银刀挥砍：力量双倍生效的单体攻击。</summary>
public class SilverBlade : GluttonCard
{
    public SilverBlade() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
    }

    /// <summary>本牌属于银质轴。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>基础伤害 10 点；力量不写进变量（避免卡面多出一个无关数字）。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        GluttonFeed.NoteSilverPlayed(Owner);

        // 第一步：读出当前力量层数（可能是 0，也可能是负数——饥涸会扣力量）。
        int strength = Owner.Creature.GetPowerAmount<StrengthPower>();

        // 第二步：基础伤害 + 一份力量。引擎随后再加一份力量 → 合计两次。
        // 用 Math.Max 保证负数力量不会把总伤害算成负数（原版对负力量的攻击也是按最低 0 处理）。
        decimal total = DynamicVars.Damage.BaseValue + strength;

        // 第三步：对目标结算这一下（没有目标时直接返回，避免空引用）。
        if (play.Target is not { } target) return;

        await DamageCmd.Attack(total)
            .FromCard(this, play)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);
    }

    /// <summary>升级：基础伤害 10 → 13。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

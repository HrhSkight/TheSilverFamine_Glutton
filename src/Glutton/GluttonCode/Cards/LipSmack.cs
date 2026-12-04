using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「唇齿留香」：3 费稀有攻击，造成 1 点伤害；每打出一次，永久增加「当前饱食层数」点伤害；消耗。
 *
 * 关键：这是**单卡永久成长**，必须照原版「巨镰」(TheScythe) 的写法，而不是静态存档字段：
 *   1) 成长值放在本实例的 [SavedProperty] 属性里（SavedProperty 会随卡牌一起进存档）；
 *   2) 每场战斗开始时牌组里的卡会被克隆进抽牌堆，所以战斗内的改动要同步回 DeckVersion，
 *      否则打完这场伤害就退回原值——原版巨镰就是 self.BuffFromPlay + (DeckVersion as TheScythe)?.BuffFromPlay；
 *   3) 属性 setter 里同步 DynamicVars.Damage.BaseValue，反序列化恢复时卡面才会显示正确数值。
 *
 * （早期版本用 BaseLib 的 SavedSpireField 存成长值，那是**整个模型共享一份**的静态存档，
 *  会导致所有副本共用同一个计数器、并且跨局延续，语义不对，已废弃。）
 */
public class LipSmack : GluttonCard
{
    private const int BaseDamage = 1;

    private int _increasedDamage;

    public LipSmack() : base(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    {
    }

    /// <summary>永久成长的总量（原版巨镰的 IncreasedDamage）。</summary>
    [SavedProperty]
    public int IncreasedDamage
    {
        get => _increasedDamage;
        set
        {
            AssertMutable();
            _increasedDamage = value;
            DynamicVars.Damage.BaseValue = BaseDamage + _increasedDamage;
        }
    }

    /// <summary>自身消耗：打一次就成长一次，留在手里会滚雪球。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        IsUpgraded ? [CardKeyword.Exhaust, CardKeyword.Retain] : [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(BaseDamage + _increasedDamage, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target, "cardPlay.Target");

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);

        // 成长量 = 打出这张牌「当时」的饱食层数。
        var gain = GluttonFeed.Sated(Owner);
        Buff(gain);
        (DeckVersion as LipSmack)?.Buff(gain);
    }

    /// <summary>
    /// 升级：获得「保留」（v0.4.0 反馈 9）。
    /// 只写在 `CanonicalKeywords` 里是不够的 —— 关键词在构造时就定下来了，
    /// 升级不会重算 `CanonicalKeywords`，所以必须在 `OnUpgrade` 里显式加一次。
    /// </summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);

    private void Buff(int amount)
    {
        if (amount == 0)
        {
            return;
        }

        IncreasedDamage += amount;
    }
}

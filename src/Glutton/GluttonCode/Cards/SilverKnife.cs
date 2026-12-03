using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「银质餐刀」（R124）：0 费 TOKEN 攻击，对全体造成 2 伤害（升级 4），抽 1，消耗。
 * 它是「银质」轴的填充牌：由多张牌生成（银质液珠、银溶液药水、银枪列队…），
 * 定位是"便宜、能过牌、能触发银质"的子弹，因此必须留在 Token 池里，不能污染角色卡池。
 * 实现要点：
 *   1) 伤害与抽牌都走 DynamicVar（Damage / Cards），升级只改变量，描述靠 {Damage:diff()} 高亮；
 *   2) CanonicalTags 挂 GluttonTags.Silver，供「银质」相关判定（`card.Tags.Contains(CardTag.Silver)`）使用；
 *   3) 全体攻击用 TargetType.AllEnemies + CommonActions.CardAttack，无需手动遍历敌人。
 */
public class SilverKnife : GluttonTokenCard
{
    public SilverKnife() : base(0, CardType.Attack, TargetType.AllEnemies)
    {
    }

    /// <summary>打上「银质」标签：设计稿约定"名字带银即算银质"，这里用标签固化，避免以后改名失效。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>一次性填充牌，打完就进消耗堆。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(2, ValueProp.Move),
        new CardsVar(1)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 先打伤害：CardAttack 会按 TargetType.AllEnemies 自动选择全部敌人。
        await CommonActions.CardAttack(this, play).Execute(ctx);
        // 再抽牌：抽牌数取 Cards 变量，保证与卡面描述同源。
        await CommonActions.Draw(this, ctx);
    }

    /// <summary>升级：伤害 2 → 4（设计稿 R124 的升级值）。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

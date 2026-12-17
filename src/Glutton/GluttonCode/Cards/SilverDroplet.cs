using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「银质液珠」（R126）：0 费 TOKEN 技能，在下个回合开始时把一张「银质火铳」放入手牌；
 * 自身消耗，升级为「保留」。**这张牌没有伤害**（用户明确纠正过，不要擅自加伤害）。
 * 它不直接做任何事，只挂一个"延迟结算载体" Power（SilverReloadPower），
 * 由那个 Power 在 BeforeHandDraw 时把火铳塞进手牌并自毁。
 * 这样做的原因：回合开始的抽牌是引擎流程，用 Power 钩子比用协程/计时器稳，
 * 且"下个回合开始时"的语义与原版延迟类效果（如下一回合抽牌）完全一致。
 */
public class SilverDroplet : GluttonTokenCard
{
    public SilverDroplet() : base(0, CardType.Skill, TargetType.Self)
    {
    }

    /// <summary>「银质」标签。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>消耗：液珠用过就没了，避免无限再生。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    /// <summary>要生成的张数做成变量，描述里写 {MusketCount:diff()}。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("MusketCount", 1)];

    /// <summary>v0.2.1 关联卡牌：下回合会塞进手牌的「银质火铳」（升级版预览火铳+）。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<SilverMusket>(upgrade: IsUpgraded),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // v0.5.7.2：先同步标记该液滴的环绕物为「等待装填」，避免在下面的 await 期间
        // 卡牌离开手牌后先被当成普通消耗而播放消散。
        GluttonVfx.NotifySilverDropletReloadStarted(Owner, this);

        // 把"下回合给火铳"的承诺交给 Power：Amount = 要生成的张数。
        await PowerCmd.Apply<SilverReloadPower>(ctx, Owner.Creature,
            DynamicVars["MusketCount"].IntValue, Owner.Creature, this);

        // v0.5.4.13：升级版要生成「银质火铳+」—— Power 看不到卡牌有没有升级，这里把升级态写进去。
        // 用 |= 而不是 =：先打普通液珠再打液珠+ 时，不能被后一次的 false 把升级态顶掉。
        if (Owner.Creature.GetPower<SilverReloadPower>() is { } reload)
        {
            reload.Upgraded |= IsUpgraded;
        }

    }

    /// <summary>
    /// 升级：获得「保留」，让这张延迟牌能被留到需要的回合；
    /// 同时因为 IsUpgraded 为真，下回合生成的是「银质火铳+」（OnPlay 会把升级态写进 Power）。
    /// </summary>
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

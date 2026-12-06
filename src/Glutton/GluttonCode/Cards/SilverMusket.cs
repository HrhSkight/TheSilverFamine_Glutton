using BaseLib.Utils;
using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「银质火铳」（R125）：0 费 TOKEN 攻击，造成 16 伤害（升级 22）；
 * 打完之后把**手中所有**「银质火铳」变化为「银质液珠」，自身消耗。
 * 它是银质轴的"换弹"节奏点：火铳打一发 → 变液珠 → 下回合液珠再生一张火铳，
 * 形成"打—换—再打"的小循环，所以不能进角色卡池。
 * 实现要点：
 *   1) 先结算伤害，再变形，避免把自己也算进"手中所有火铳"（自己已在出牌区）；
 *   2) 用 CardCmd.Transform(旧牌, 新牌实例) 做原地替换，保留手牌位置；
 *   3) 新实例用 CombatState.CreateCard<T>(Owner)，确保归属与战斗上下文正确。
 */
public class SilverMusket : GluttonTokenCard
{
    public SilverMusket() : base(0, CardType.Attack, TargetType.AnyEnemy)
    {
    }

    /// <summary>「银质」标签，供银质相关效果识别。</summary>
    protected override HashSet<CardTag> CanonicalTags => [GluttonTags.Silver];

    /// <summary>消耗：这张牌是一次性的弹药。</summary>
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(16, ValueProp.Move)];

    /// <summary>v0.2.1 关联卡牌：打完后手里所有火铳会变成「银质液珠」。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips =>
    [
        GluttonTips.CardPreview<SilverDroplet>(IsUpgraded),
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 第一步：结算这一发子弹的伤害（单体，TargetType.AnyEnemy）。
        await CommonActions.CardAttack(this, play).Execute(ctx);

        // 第二步：取当前手牌；拿不到（例如战斗已结束）就直接返回，避免空引用。
        var hand = Owner.PlayerCombatState?.Hand.Cards;
        if (hand == null) return;

        // 逻辑路径不写 null 断言：取不到战斗状态就直接放弃变形（单端抛异常在多人下就是分歧）。
        if (CombatState is not { } combatState) return;

        // 第三步：把手里每一张「银质火铳」原地换成「银质液珠」。
        // 先 ToList() 再遍历，防止在遍历原集合时被 Transform 修改导致异常。
        foreach (var musket in hand.OfType<SilverMusket>().ToList())
        {
            var droplet = combatState.CreateCard<SilverDroplet>(Owner);

            // v0.5.3.0 反馈 1：火铳+ 换出来的也必须是液珠+，否则升级白升。
            // 判的是"被换掉的那一张"，手里可能同时有普通火铳。
            if (musket.IsUpgraded)
            {
                droplet.UpgradeInternal(silent: true);
                droplet.FinalizeUpgradeInternal();
            }

            await CardCmd.Transform(musket, droplet);
        }
    }

    /// <summary>升级：伤害 +6（16 → 22，v0.5.4 调平）。</summary>
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6m);
}

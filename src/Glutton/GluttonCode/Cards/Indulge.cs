using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「放任」：1 费罕见攻击 —— 造成 11 伤害，随机吞食手中一张牌；若吞食的是「佳肴」，重复一次。
 * 升级：伤害 14。
 *
 * 1) 设计口径（用户 m15518）：吃到佳肴就**继续吞**，直到手牌为空或吞到非佳肴为止（不是只重复一次）。
 * 2) 吞食走 GluttonFeed.Eat（会触发 OnEat 之类的钩子，和「食不厌精」这类联动一致）。
 * 3) 手里没牌时直接跳过，不报错。
 *
 * v0.5.4.15 修复（探伤 2026-12-14「放任死循环卡死」）：
 * 旧实现的 while (repeat) 循环里没有任何"是否真的推进了"的判断。一旦这次吞食把最后一个敌人打死，
 * 战斗进入 ending 态后 `CardCmd.Exhaust` 会静默空转（CardCmd.cs:257 直接 return null），
 * 牌掉不下去、手牌数不变 → `repeat` 永远为 true → 同步死循环，主线程再也让不出一帧。
 * v0.5.4.16：按设计恢复"吃到佳肴就继续吞"的循环（0.5.4.15 误加的上限已撤销），保留两道安全护栏：
 *   a) 每轮开头 `IsOverOrEnding` 早退（战斗已结束就收手）；
 *   b) 选中的牌仍留在手牌 = 根本没被消耗（Exhaust 空转），立刻收手；
 *   c) 吞到的不是佳肴 → 收手（本来就是设计终止条件）。
 */
public class Indulge : GluttonCard
{
    public Indulge() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(11, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target, "cardPlay.Target");

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(ctx);

        // 设计口径：吃到佳肴就继续吞，直到手牌为空或吞到非佳肴为止。
        while (true)
        {
            // 战斗已进入结束态：别再动（引擎的 Exhaust 此时会静默空转，见文件头说明）。
            if (CombatManager.Instance.IsOverOrEnding)
            {
                return;
            }

            List<CardModel> hand = CardPile.GetCards(Owner, PileType.Hand).ToList();
            if (hand.Count == 0)
            {
                return;
            }

            CardModel? pick = GluttonFeed.Pick(Owner, hand);
            if (pick == null)
            {
                return;
            }

            await GluttonFeed.Eat(ctx, Owner, [pick], this);

            // 护栏：选中的牌仍留在手牌 = 它根本没被消耗（Exhaust 在战斗结束态会静默空转），立刻收手。
            // 这里看单张牌而不是手牌总数 —— 佳肴的消耗效果可能往手里加牌，总数不变不代表没吞掉。
            if (pick.Pile?.Type == PileType.Hand)
            {
                return;
            }

            // 吃到的不是佳肴：不再重复（设计终止条件）。
            if (!GourmetKit.Is(pick))
            {
                return;
            }

            // 吃到佳肴 → 继续下一轮，直到手牌为空/非佳肴/战斗结束/牌没被消耗。
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

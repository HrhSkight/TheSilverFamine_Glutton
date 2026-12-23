using Glutton.Api;
using Glutton.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「放任」：1 费罕见攻击 —— 造成 11 伤害，随机吞食手中一张牌；若吞食的是「佳肴」，重复这张卡一次。
 * 升级：伤害 14。
 *
 * 1) 设计口径（用户 m15518 / m15560）：重复的是**整个流程**（伤害 + 随机吞食），
 *    吃到佳肴就把整张卡的效果再来一遍，直到手牌为空或吞到非佳肴为止。
 * 2) 吞食走 GluttonFeed.Eat（会触发 OnEat 之类的钩子，和「食不厌精」这类联动一致）。
 * 3) 手里没牌时直接跳过，不报错。
 *
 * v0.5.4.15 修复（探伤 2026-12-14「放任死循环卡死」）：
 * 旧实现的 while (repeat) 循环里没有任何"是否真的推进了"的判断。一旦这次吞食把最后一个敌人打死，
 * 战斗进入 ending 态后 `CardCmd.Exhaust` 会静默空转（CardCmd.cs:257 直接 return null），
 * 牌掉不下去、手牌数不变 → `repeat` 永远为 true → 同步死循环，主线程再也让不出一帧。
 * 现在保留两道安全护栏（v0.5.4.16 撤销了误加的 2 次上限）：
 *   a) 每轮吞食前 `IsOverOrEnding` 早退（战斗已结束就不再吞、也不再重复伤害）；
 *   b) 选中的牌仍留在手牌 = 根本没被消耗（Exhaust 空转），立刻收手；
 *   c) 吞到的不是佳肴 → 收手（本来就是设计终止条件）。
 *   d) 目标敌人被这一轮伤害击杀 → 立刻收手，不再吞食手牌（v0.5.6.12 反馈）：
 *      卡牌的目标已死，重复的伤害与后续吞食都不应继续结算。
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

        var combatState = Owner.Creature.CombatState;
        if (combatState == null) return;

        await CreatureCmd.TriggerAnim(Owner.Creature, "Attack", Owner.Character?.AttackAnimDelay ?? 0.25f);
        await using AttackContext attackContext = await AttackCommand.CreateContextAsync(combatState, ctx, play);

        // 设计口径（用户 m15560）：重复的是**整个流程**（伤害 + 随机吞食）；
        // 吃到佳肴就把整张卡再结算一次，直到手牌为空或吞到非佳肴为止。
        while (true)
        {
            // 重复的伤害也在战斗结束态停手（AttackCommand 内本来也会因 IsOverOrEnding 跳过，这里显式收口）。
            if (CombatManager.Instance.IsOverOrEnding)
            {
                return;
            }

            // 目标已死（例如重复伤害击杀了它）：不重复伤害，也不再吞食手牌。
            if (play.Target.IsDead)
            {
                return;
            }

            DamageTargetData[] targetData =
            [
                new DamageTargetData(play.Target)
                {
                    hitVfx = "vfx/vfx_attack_slash",
                    playVfxOnCreatureCenter = true,
                },
            ];
            IEnumerable<DamageResult> results = await CreatureCmd.Damage(
                ctx,
                targetData,
                DynamicVars.Damage.BaseValue,
                ValueProp.Move,
                Owner.Creature,
                this,
                play);
            attackContext.AddHit(results);

            // 战斗已进入结束态：别再动（引擎的 Exhaust 此时会静默空转，见文件头说明）。
            if (CombatManager.Instance.IsOverOrEnding)
            {
                return;
            }

            // 这一轮伤害击杀了目标敌人：立刻停止，不再吞食手牌。
            if (play.Target.IsDead)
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

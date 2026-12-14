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
 * 1) 「重复一次」= 最多**再吞一张**，不是循环到吃不出佳肴为止 —— 用 for (i < 2) 硬性封顶。
 * 2) 吞食走 GluttonFeed.Eat（会触发 OnEat 之类的钩子，和「食不厌精」这类联动一致）。
 * 3) 手里没牌时直接跳过，不报错。
 *
 * v0.5.4.15 修正（探伤 2026-12-14「放任死循环卡死」）：
 * 旧实现是 `while (repeat)`，fail 只取决于"这张是不是佳肴"。一旦这次吞食把最后一个敌人打死，
 * 战斗进入 ending 态后 `CardCmd.Exhaust` 会静默空转（CardCmd.cs:257 直接 return null），
 * 牌掉不下去、手牌数不变 → `repeat` 永远为 true → 同步死循环，主线程再也让不出一帧。
 * 现在三重护栏：a) for 两次封顶；b) 每轮开头检查 `IsOverOrEnding` 早退；
 * c) 以"选中的牌是否真的离开手牌"作为退出条件（离开手牌 = 已被消耗；仍在手牌 = 空转，立刻收手）。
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

        // 「若吞食的是佳肴，重复一次」= 最多再吞 1 张（共 2 张），不是循环到吃不出佳肴为止。
        for (int i = 0; i < 2; i++)
        {
            // 战斗已进入结束态：别再动（引擎的 Exhaust 此时会静默空转，见文件头 v0.5.4.15 说明）。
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

            // 吃到的不是佳肴：不再重复。
            if (!GourmetKit.Is(pick))
            {
                return;
            }
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

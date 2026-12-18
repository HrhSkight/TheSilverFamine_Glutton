/**
 * 就坐 —— v0.5.4.3 反馈 1：初始卡组新增，1(0) 费技能，选一张手牌吞食并获得 2 点临时敏捷。
 *
 * 实现要点：
 *   1) 吞食走 GluttonFeed.Eat（单张 = 一次吞食事件），与其他牌口径一致；
 *   2) 「临时敏捷」用 SitDownDexterityPower（TemporaryDexterityPower 子类），
 *      引擎在该方回合结束时自动扣回，不用自己写清理；
 *   3) 升级只减费（1 → 0）。
 */

using Glutton.Api;
using Glutton.Mechanics;
using Glutton.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Cards;

/// <summary>就坐：坐下吃一口，顺手变灵活一点。</summary>
public class SitDown : GluttonCard
{
    public SitDown() : base(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Dexterity", 2m)];

    /// <summary>高亮条件与「冷碟」一致：手牌里有可吞食的佳肴时描金。</summary>
    protected override bool ShouldGlowGoldInternal => HandHasGourmet();

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (!GluttonGuard.IsStillInRun(Owner)) return;

        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 1, 1) { Cancelable = true };
        var picked = await CardSelectCmd.FromHand(ctx, Owner, prefs, null, this);
        CardModel? pick = picked.FirstOrDefault();

        if (pick is not null)
        {
            await GluttonFeed.Eat(ctx, Owner, [pick], this);
        }

        await PowerCmd.Apply<SitDownDexterityPower>(
            ctx, Owner.Creature, DynamicVars["Dexterity"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

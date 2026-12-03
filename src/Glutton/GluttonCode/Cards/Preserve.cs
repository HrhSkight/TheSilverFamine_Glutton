using Glutton.Api;
using Glutton.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「妥善保存」：1 费罕见能力 —— 所有「佳肴」获得「保留」；升级：固有。
 * 保留是**动态授予**的（PreservePower.TryModifyKeywordsInCombat），
 * 所以新抽到的佳肴照样有保留、能力消失后自动失效。
 */
public class Preserve : GluttonCard
{
    public Preserve() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<PreservePower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

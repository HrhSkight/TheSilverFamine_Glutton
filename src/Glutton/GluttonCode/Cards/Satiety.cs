using Glutton.Api;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Glutton.Cards;

/**
 * 【实现思路】
 * 设计稿「饱足」：2 费罕见技能 —— 将随机 2 张「佳肴」加入手中，你当前每有一张佳肴，获得 6 格挡；升级 7。
 *
 * 1) 先加牌、再数手牌 —— 顺序很重要：新加的 2 张也算"当前手中的佳肴"，这符合"先上菜再吃饱"的直觉，
 *    也让这张卡的收益随「大宴会!」这类铺场牌线性增长。
 * 2) 格挡值用 BlockVar，附魔（灵巧等）能正常放大（见 v0.2.4 鉴赏家的教训）。
 */
public class Satiety : GluttonCard
{
    public Satiety() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new IntVar("Dishes", 2m),
        new BlockVar("PerGourmet", 6m, ValueProp.Move)
    ];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await GourmetKit.AddRandomToHand(ctx, Owner, DynamicVars["Dishes"].IntValue);

        int gourmets = GourmetKit.InHand(Owner).Count;
        if (gourmets <= 0)
        {
            return;
        }

        var per = (BlockVar)DynamicVars["PerGourmet"];
        await CreatureCmd.GainBlock(Owner.Creature, per.BaseValue * gourmets, ValueProp.Move, play);
    }

    protected override void OnUpgrade() => DynamicVars["PerGourmet"].UpgradeValueBy(1m);
}

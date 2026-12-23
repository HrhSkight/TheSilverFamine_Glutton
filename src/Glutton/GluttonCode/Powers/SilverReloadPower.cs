using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>
/// 银质装填：内部能力，不对应设计稿上的任何一张牌。
/// 「银质液珠」用它按条目记录「每次打出的数量与升级态」——
/// 普通/升级液珠分别生成普通/升级火铳，互不覆盖；回合开始的抽牌前触发一次后自毁。
/// </summary>
public class SilverReloadPower : GluttonPower
{
    private sealed class PendingReload
    {
        public int Count;
        public bool Upgraded;
    }

    private sealed class InternalData
    {
        public List<PendingReload> PendingReloads { get; } = new();
    }

    protected override object? InitInternalData() => new InternalData();

    private InternalData Data => GetInternalData<InternalData>();

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool AllowNegative => false;

    internal void AddPending(int count, bool upgraded)
    {
        if (count <= 0) return;
        Data.PendingReloads.Add(new PendingReload { Count = count, Upgraded = upgraded });
    }

    /// <summary>回合开始、抽牌之前触发：按列表把每次等待装填的火铳塞进手牌，然后移除自身。</summary>
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player) return;

        var createdMuskets = new List<CardModel>();
        if (Data.PendingReloads.Count > 0)
        {
            foreach (PendingReload pending in Data.PendingReloads)
            {
                for (int i = 0; i < pending.Count; i++)
                {
                    CardModel musket = combatState.CreateCard<Cards.SilverMusket>(player);
                    if (pending.Upgraded)
                        CardCmd.Upgrade(musket);

                    await CardPileCmd.AddGeneratedCardToCombat(musket, PileType.Hand, player);
                    createdMuskets.Add(musket);
                }
            }
        }
        else
        {
            // 读档/异常导致列表为空时，退化为按 Amount 生成普通火铳，避免吞掉全部收益。
            for (int i = 0; i < Amount; i++)
            {
                CardModel musket = combatState.CreateCard<Cards.SilverMusket>(player);
                await CardPileCmd.AddGeneratedCardToCombat(musket, PileType.Hand, player);
                createdMuskets.Add(musket);
            }
        }

        Data.PendingReloads.Clear();

        // v0.5.7.2：通知环绕表现把等待装填的液滴变为这些火铳。
        GluttonVfx.NotifySilverReloadResolved(player, createdMuskets);
        await PowerCmd.Remove(this);
    }

    /// <summary>描述里点名了「银质火铳」，按未结算的普通/升级态分别预览。</summary>
    protected override IEnumerable<IHoverTip> RelatedCardTips
    {
        get
        {
            bool hasNormal = Data.PendingReloads.Any(p => !p.Upgraded);
            bool hasUpgraded = Data.PendingReloads.Any(p => p.Upgraded);
            if (!hasNormal && !hasUpgraded)
                return [GluttonTips.CardPreview<Cards.SilverMusket>(upgrade: false)];

            var tips = new List<IHoverTip>();
            if (hasNormal)
                tips.Add(GluttonTips.CardPreview<Cards.SilverMusket>(upgrade: false));
            if (hasUpgraded)
                tips.Add(GluttonTips.CardPreview<Cards.SilverMusket>(upgrade: true));
            return tips;
        }
    }
}

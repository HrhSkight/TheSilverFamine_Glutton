using Glutton.Api;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;

namespace Glutton.Powers;

/// <summary>
/// 「妥善保存」：只要这个能力在场，你的所有「佳肴」都获得「保留」。
/// 用 TryModifyKeywordsInCombat（原版 PhantomBladesPower 给手里的小刀加保留，是同一套机制）——
/// 它会在每次关键词被查询时动态加，所以**不需要**遍历现有手牌，新抽到的佳肴也自动生效；
/// 能力被移除后自动失效，不会把 Retain 永久写进卡里。
/// </summary>
public class PreservePower : GluttonPower
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool AllowNegative => false;

    public override bool TryModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
    {
        if (card.Owner != Owner.Player || !GourmetKit.Is(card)) return false;

        return keywords.Add(CardKeyword.Retain);
    }

    /// <summary>能力生效瞬间刷新一次手牌关键词，让界面立刻出现「保留」。</summary>
    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        if (Owner.Player is { PlayerCombatState: not null } player)
        {
            foreach (CardModel card in CardPile.GetCards(player, PileType.Hand))
            {
                card.InvokeKeywordsChanged();
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>能力消失时也要刷回去，否则卡面会残留「保留」。</summary>
    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.Player is { PlayerCombatState: not null } player)
        {
            foreach (CardModel card in CardPile.GetCards(player, PileType.Hand))
            {
                card.InvokeKeywordsChanged();
            }
        }

        return Task.CompletedTask;
    }
}

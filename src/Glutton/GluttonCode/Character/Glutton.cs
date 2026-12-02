using BaseLib.Abstracts;
using Glutton.Api;
using Glutton.Cards;
using Glutton.Relics;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using Godot;

namespace Glutton.Character;

/// <summary>
/// 角色「贪食」。继承 PlaceholderCharacterModel：场景/图标/音效全部复用原版 ironclad，
/// 原型阶段因此不需要任何角色美术资源。
/// </summary>
public class Glutton : PlaceholderCharacterModel
{
    /// <summary>
    /// 角色标识。游戏的 Player.CharacterId 是 ModelId，实际取值为 Id.Entry，
    /// 即「前缀 + 类名 slug」= GLUTTON-GLUTTON；本地化 key 因此是 GLUTTON-GLUTTON.title。
    /// </summary>
    public const string CharacterId = "Glutton";

    public override Color NameColor => new("c8a24a");

    public override CharacterGender Gender => CharacterGender.Neutral;

    public override int StartingHp => 48;

    public override CardPoolModel CardPool => ModelDb.CardPool<GluttonCardPool>();

    public override RelicPoolModel RelicPool => ModelDb.RelicPool<GluttonRelicPool>();

    public override PotionPoolModel PotionPool => ModelDb.PotionPool<GluttonPotionPool>();

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<StrikeIronclad>(),
        ModelDb.Card<StrikeIronclad>(),
        ModelDb.Card<StrikeIronclad>(),
        ModelDb.Card<StrikeIronclad>(),
        ModelDb.Card<DefendIronclad>(),
        ModelDb.Card<DefendIronclad>(),
        ModelDb.Card<DefendIronclad>(),
        ModelDb.Card<DefendIronclad>(),
        ModelDb.Card<DefendIronclad>(),
        ModelDb.Card<Taste>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<SilverForkKnife>()];
}

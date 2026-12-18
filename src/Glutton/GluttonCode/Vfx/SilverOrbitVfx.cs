using System;
using System.Collections.Generic;
using System.Linq;
using Glutton.Cards;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Entities.Players;

namespace Glutton.Vfx;

/// <summary>
/// 银质火铳 / 银质液滴的环绕占位演出（v0.5.7.0）。
///
/// 行为对齐原版储君的君王之剑环绕：
///  - 每个玩家角色（包括多人模式下所有玩家，机主本地渲染）在自身 NCreature 下挂一份管理器；
///  - 实时读取该玩家手牌中的银质火铳与银质液滴，共用同一条竖直圆环轨道；
///  - 每帧按「自身相位 + 轨道推进」自动绕角色运行；圆环长轴相对竖轴顺时针倾斜约 45°，
///    运行方向为顺时针；圆环平面竖直且垂直于面向敌人的方向，
///    火铳/液滴的枪口/尖端统一沿 +X 方向指向敌人（垂直于圆环平面）；
///  - 靠近角色背后半圈时移到角色视觉层之下，前半圈移到之上。
///  - 银质液滴被打出（触发银质装填）后保留在轨道上，下回合开始时变成银质火铳；
///    只有液滴在未触发银质装填的情况下被消耗，才播放消散动画。
///
/// 环绕物使用 2026-12-18 美术产出的透明底精灵（128×128 预缩放）；贴图缺失时
/// 仍回退到 _Draw 画的程序化银色剪影。
/// 后续扩展点：
///  - 银质火铳被使用时的开火动画；
///  - 银质火铳被变化成银质液滴时的转化动画；
///  - 银质火铳打出并消耗后化成小液滴消散；
///  - 下回合开始银质火铳加入手牌时的显现/转变动画。
/// 这些事件统一由 <see cref="GluttonVfx"/> 转发到本类上扩展。
/// </summary>
internal sealed partial class SilverOrbitVfx : Node2D
{
    private sealed class OrbitItem
    {
        public required CardModel Card;
        public required OrbitItemNode Node;
        public float Age;
        public bool Behind;
        public bool Removed;
        public bool PendingReload;
    }

    // ---- 占位轨道参数（可调） -----------------------------------------------------------
    // 竖直圆环：竖直半径为真实半径，水平方向是纵深投影后的压扁宽度。
    private const float OrbitRadiusX = 40f;
    private const float OrbitRadiusY = 120f;
    private const float OrbitDepthScale = 0.1f;
    // 长轴相对竖轴顺时针倾斜 45°（屏幕坐标 y 向下，正角度在视觉上为顺时针）。
    private const float OrbitTiltRadians = Mathf.Pi / 4f;
    private const float OrbitAngularSpeed = 1.05f;
    private const float CenterYOffset = 0f;
    private const float PopInSeconds = 0.18f;

    private readonly List<OrbitItem> _items = new();
    private double _phase;
    private static readonly List<SilverOrbitVfx> ActiveInstances = new();

    internal NCreature? Creature { get; set; }

    public override void _Ready()
    {
        SetProcess(true);
        ActiveInstances.Add(this);
    }

    public override void _ExitTree()
    {
        ActiveInstances.Remove(this);
        ClearItems();
    }

    public override void _Process(double delta)
    {
        if (Creature is not { } creature || !IsInstanceValid(creature) || creature.Entity?.Player is not { } player)
        {
            ClearItems();
            return;
        }

        // 只给玩家本人的主角色挂环绕，不给宠物/召唤物挂。
        if (!ReferenceEquals(player.Creature, creature.Entity))
        {
            ClearItems();
            return;
        }

        var hand = player.PlayerCombatState?.Hand.Cards;
        SyncItems(hand);

        if (_items.Count == 0)
        {
            return;
        }

        _phase = (_phase + OrbitAngularSpeed * delta) % Mathf.Tau;
        Vector2 centerGlobal = creature.VfxSpawnPosition + new Vector2(0f, CenterYOffset);
        int count = _items.Count;

        for (int i = 0; i < count; i++)
        {
            OrbitItem item = _items[i];
            if (item.Removed)
            {
                continue;
            }

            double angle = _phase + i * Mathf.Tau / count;
            float cos = (float)Math.Cos(angle);
            float sin = (float)Math.Sin(angle);

            // 先构造竖直圆环的投影椭圆，再把它整体顺时针旋转 45°。
            float baseX = cos * OrbitRadiusX;
            float baseY = sin * OrbitRadiusY;
            float cs = Mathf.Cos(OrbitTiltRadians);
            float sn = Mathf.Sin(OrbitTiltRadians);
            Vector2 globalPos = centerGlobal + new Vector2(
                baseX * cs - baseY * sn,
                baseX * sn + baseY * cs);
            item.Node.GlobalPosition = globalPos;

            // 圆环平面竖直且垂直于面向敌人的方向；火铳枪口/液滴尖端垂直于圆环平面指向敌人（+X）。
            item.Node.GlobalRotation = 0f;

            // 占位入场：从 0 弹到 1。
            item.Age += (float)delta;
            float pop = Mathf.Clamp(item.Age / PopInSeconds, 0f, 1f);
            float eased = 1f - (1f - pop) * (1f - pop);
            float depthScale = 1f + OrbitDepthScale * cos;
            item.Node.Scale = new Vector2(eased * depthScale, eased * depthScale);

            // cos 是纵深方向：负半圈（远侧）在角色背后，正半圈（近侧）在角色前面。
            bool behind = cos < 0f;
            if (behind != item.Behind)
            {
                item.Behind = behind;
                int index = behind ? 0 : creature.GetChildCount() - 1;
                creature.MoveChildSafely(item.Node, index);
            }
        }
    }

    private void SyncItems(IEnumerable<CardModel>? hand)
    {
        List<CardModel> handCards = hand?
            .Where(card => card is SilverMusket or SilverDroplet)
            .ToList() ?? new List<CardModel>();

        // 先移除已经不在手牌里的环绕物。
        for (int i = _items.Count - 1; i >= 0; i--)
        {
            OrbitItem item = _items[i];
            bool stillInHand = handCards.Any(card => ReferenceEquals(card, item.Card));
            if (stillInHand)
            {
                continue;
            }

            // 打出后已触发「银质装填」的液滴留在轨道上，等下一回合变成火铳。
            if (item.PendingReload && item.Card is SilverDroplet)
            {
                continue;
            }

            // 没有触发装填就离开手牌（被其他效果消耗等）的液滴才播放消散动画。
            bool dissolve = item.Card is SilverDroplet;
            RemoveItem(item, dissolve);
            _items.RemoveAt(i);
        }

        // 再加入新手牌。
        foreach (CardModel card in handCards)
        {
            bool exists = _items.Any(item => ReferenceEquals(item.Card, card));
            if (exists)
            {
                continue;
            }

            OrbitKind kind = KindOf(card);
            var node = new OrbitItemNode { Kind = kind };
            if (Creature is { } owner)
            {
                owner.AddChildSafely(node);
            }
            _items.Add(new OrbitItem
            {
                Card = card,
                Node = node,
                Age = 0f,
                Behind = false,
            });
        }

        // 同一实例若类型发生变化（例如未来原地转化），同步占位图形。
        foreach (OrbitItem item in _items)
        {
            OrbitKind kind = KindOf(item.Card);
            if (item.Node.Kind != kind)
            {
                item.Node.Kind = kind;
                item.Node.QueueRedraw();
            }
        }
    }

    private void ClearItems()
    {
        foreach (OrbitItem item in _items)
        {
            RemoveItem(item, dissolve: false);
        }
        _items.Clear();
    }

    private static void RemoveItem(OrbitItem item, bool dissolve)
    {
        if (item.Removed)
        {
            return;
        }

        item.Removed = true;
        if (!IsInstanceValid(item.Node))
        {
            return;
        }

        if (dissolve)
        {
            item.Node.PlayDissolve();
        }
        else
        {
            item.Node.QueueFree();
        }
    }

    internal static void NotifyDropletReloadStarted(Player player, CardModel droplet)
    {
        foreach (SilverOrbitVfx vfx in ActiveInstances.ToArray())
        {
            if (!IsInstanceValid(vfx) || vfx.Creature is not { } creature || !ReferenceEquals(creature.Entity?.Player, player))
            {
                continue;
            }

            vfx.MarkPendingReload(droplet);
        }
    }

    internal static void NotifyReloadResolved(Player player, IReadOnlyList<CardModel> muskets)
    {
        foreach (SilverOrbitVfx vfx in ActiveInstances.ToArray())
        {
            if (!IsInstanceValid(vfx) || vfx.Creature is not { } creature || !ReferenceEquals(creature.Entity?.Player, player))
            {
                continue;
            }

            vfx.ResolvePendingReload(muskets);
        }
    }

    private void MarkPendingReload(CardModel droplet)
    {
        foreach (OrbitItem item in _items)
        {
            if (ReferenceEquals(item.Card, droplet))
            {
                item.PendingReload = true;
                return;
            }
        }
    }

    private void ResolvePendingReload(IReadOnlyList<CardModel> muskets)
    {
        foreach (CardModel musket in muskets)
        {
            OrbitItem? pending = _items.FirstOrDefault(item => !item.Removed && item.PendingReload);
            if (pending == null)
            {
                break;
            }

            // 装填是在多个 await 中逐张加入手牌的，这期间 SyncItems 可能已经为新手牌
            // 建好了一个火铳环绕物；这里移除它，把原来的液滴环绕物原地变成火铳，
            // 避免同一张火铳出现两个环绕物。
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                OrbitItem other = _items[i];
                if (!ReferenceEquals(other, pending) && ReferenceEquals(other.Card, musket))
                {
                    RemoveItem(other, dissolve: false);
                    _items.RemoveAt(i);
                }
            }

            pending.Card = musket;
            pending.PendingReload = false;
            pending.Node.Kind = OrbitKind.Musket;
            pending.Node.QueueRedraw();
            // 触发一次弹入，作为液滴→火铳的变形提示。
            pending.Age = 0f;
        }
    }

    private static OrbitKind KindOf(CardModel card)
    {
        return card is SilverMusket ? OrbitKind.Musket : OrbitKind.Droplet;
    }
}

internal enum OrbitKind
{
    Musket,
    Droplet,
}

/// <summary>
/// 环绕占位节点：程序化银白剪影，沿本地 +X 方向朝前。
/// </summary>
internal sealed partial class OrbitItemNode : Node2D
{
    // 2026-12-18 美术产出：512 透明底画布等比缩放到 128 后同步进 pck。
    private const string MusketTexturePath = "res://Glutton/images/vfx/silver_musket_orbit.png";
    private const string DropletTexturePath = "res://Glutton/images/vfx/silver_droplet_orbit.png";
    // 视觉尺寸：火铳约 63px 长，液滴约 26px 直径（贴图内容占 128 画布约 90%/62%）。
    private const float MusketDrawSize = 70f;
    private const float DropletDrawSize = 42f;
    private static Texture2D? _musketTexture;
    private static Texture2D? _dropletTexture;

    private static readonly Color SilverLight = new("E8F1FB");
    private static readonly Color SilverMid = new("AAB8C8");
    private static readonly Color SilverDark = new("3B4A5C");
    private static readonly Color SilverShadow = new("1F2A36");

    internal OrbitKind Kind { get; set; }

    private const float DissolveSeconds = 0.28f;
    private bool _dissolving;
    private float _dissolveAge;
    private Vector2 _dissolveStartScale = Vector2.One;

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Linear;
    }

    internal void PlayDissolve()
    {
        _dissolving = true;
        _dissolveAge = 0f;
        _dissolveStartScale = Scale;
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        if (!_dissolving)
        {
            return;
        }

        _dissolveAge += (float)delta;
        float t = Mathf.Clamp(_dissolveAge / DissolveSeconds, 0f, 1f);
        float k = 1f - t;
        Scale = _dissolveStartScale * Mathf.Max(k, 0.01f);
        Modulate = new Color(1f, 1f, 1f, k);
        Position += new Vector2(0f, -18f * (float)delta);
        if (t >= 1f)
        {
            QueueFree();
        }
    }

    public override void _Draw()
    {
        if (Kind == OrbitKind.Musket)
        {
            if (!TryDrawSprite(MusketTexturePath, ref _musketTexture, MusketDrawSize))
            {
                DrawMusket();
            }
        }
        else
        {
            if (!TryDrawSprite(DropletTexturePath, ref _dropletTexture, DropletDrawSize))
            {
                DrawDroplet();
            }
        }
    }

    private bool TryDrawSprite(string path, ref Texture2D? cache, float drawSize)
    {
        Texture2D? texture = cache ??= ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
        if (texture == null)
        {
            return false;
        }

        DrawTextureRect(
            texture,
            new Rect2(-drawSize / 2f, -drawSize / 2f, drawSize, drawSize),
            tile: false);
        return true;
    }

    private void DrawMusket()
    {
        // 占位版银质火铳剪影：枪托在左、枪口在右，沿 +X 方向指向敌人。
        var outline = new Vector2[]
        {
            new(-30f, -3f), new(-20f, -5f), new(-16f, -9f), new(-11f, -7f),
            new(-6f, -6f), new(36f, -6f), new(40f, -7f), new(40f, 7f),
            new(36f, 6f), new(-6f, 6f), new(-12f, 10f), new(-20f, 6f), new(-30f, 3f),
        };
        DrawColoredPolygon(outline, SilverShadow);

        var stock = new Vector2[]
        {
            new(-28f, -2f), new(-19f, -4f), new(-15f, -7f), new(-11f, -5f),
            new(-8f, -4f), new(-8f, 4f), new(-13f, 8f), new(-19f, 5f), new(-28f, 2f),
        };
        DrawColoredPolygon(stock, SilverDark);

        DrawRect(new Rect2(-6f, -4.5f, 40f, 9f), SilverMid);
        DrawRect(new Rect2(-6f, -4.5f, 40f, 3f), SilverLight);
        DrawRect(new Rect2(34f, -5.5f, 5f, 11f), SilverDark);
        DrawRect(new Rect2(-2f, 4f, 12f, 2.5f), SilverDark);
    }

    private void DrawDroplet()
    {
        // 占位版银质液滴：尖端朝 +X，指向敌人。
        var outline = new Vector2[]
        {
            new(19f, 0f), new(9f, -9f), new(-2f, -11f), new(-12f, -7f),
            new(-17f, 0f), new(-12f, 7f), new(-2f, 11f), new(9f, 9f),
        };
        DrawColoredPolygon(outline, SilverShadow);

        var body = new Vector2[]
        {
            new(15f, 0f), new(7f, -7f), new(-2f, -8.5f), new(-10f, -5.5f),
            new(-14f, 0f), new(-10f, 5.5f), new(-2f, 8.5f), new(7f, 7f),
        };
        DrawColoredPolygon(body, SilverMid);

        var highlight = new Vector2[]
        {
            new(8f, -3f), new(2f, -6f), new(-4f, -5.5f), new(-8f, -2f),
            new(-3f, -3f), new(3f, -2.5f),
        };
        DrawColoredPolygon(highlight, SilverLight);
        DrawCircle(new Vector2(2f, 3f), 2.2f, new Color("D4E4F5"));
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using Godot.Collections;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace Glutton.Patches;

/**
 * 【实现思路】
 * 原版角色在「获得能量」时，左下角能量球会喷一圈粒子（`NEnergyCounter.OnEnergyChanged`：
 * `if (oldEnergy < newEnergy) { _backVfx?.Restart(); _frontVfx?.Restart(); }`）。
 *
 * 为什么我们之前没有：BaseLib 的 `NEnergyCounterFactory.FromLegacy` 只 new 了两个**空的**
 * `NParticlesContainer`——它没有子粒子节点，`_particles` 也是空的，`Restart()` 自然是空转。
 * 原版计数器之所以有效果，是因为它的场景里直接实例化了两个粒子场景：
 *   res://scenes/vfx/energy/ironclad/ironclad_energy_vfx_back.tscn
 *   res://scenes/vfx/energy/ironclad/ironclad_energy_vfx_front.tscn
 *
 * 本补丁的做法（不改引擎、不动 BaseLib）：
 *   在 `NEnergyCounter.Create` 之后，把这两个原版粒子场景里真正的 `GpuParticles2D`
 *   搬进 BaseLib 留的空容器，并用反射把 `NParticlesContainer._particles` 数组填好，
 *   这样 `Restart()` 就有东西可喷了。粒子颜色改成金色，以贴合本角色。
 *
 * 注意：
 *   1) 只在「获得能量」时触发是原版行为，失去能量原版本来就没有效果，这里保持一致；
 *   2) 只对本角色生效（其他角色/原版角色不受影响）；
 *   3) 全程 try/catch：拿不到资源就静默退化为"没有粒子"，绝不因为一个特效让战斗崩溃。
 */
[HarmonyPatch(typeof(NEnergyCounter), nameof(NEnergyCounter.Create))]
internal static class EnergyCounterBurstPatch
{
    private const string BackScene = "res://scenes/vfx/energy/ironclad/ironclad_energy_vfx_back.tscn";
    private const string FrontScene = "res://scenes/vfx/energy/ironclad/ironclad_energy_vfx_front.tscn";

    /// <summary>粒子的自发光颜色：暖金，和能量球的配色一致。</summary>
    private static readonly Color Tint = new Color("ffe2b0");

    private static readonly FieldInfo? ParticlesField = typeof(NParticlesContainer)
        .GetField("_particles", BindingFlags.Instance | BindingFlags.NonPublic);

    [HarmonyPostfix]
    private static void Postfix(NEnergyCounter? __result, Player player)
    {
        if (__result == null || ParticlesField == null)
        {
            return;
        }

        if (player.Character is not global::Glutton.Character.Glutton)
        {
            return;
        }

        try
        {
            Fill(__result, "EnergyVfxBack", BackScene);
            Fill(__result, "EnergyVfxFront", FrontScene);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[Glutton] 能量球粒子注入失败（不影响战斗）：{ex.Message}");
        }
    }

    private static void Fill(NEnergyCounter counter, string containerName, string scenePath)
    {
        // 用名字找而不是 GetNode("%...")：此时节点还没进场景树，唯一名不一定已注册。
        Node? container = counter.GetChildren().OfType<Node>()
            .FirstOrDefault(child => child.Name == containerName);
        if (container is not NParticlesContainer particlesContainer)
        {
            return;
        }

        PackedScene? packed = ResourceLoader.Load<PackedScene>(scenePath);
        if (packed == null)
        {
            return;
        }

        Node template = packed.Instantiate();

        // 把模板里的粒子节点搬进容器（模板会整体释放，粒子已经被移走所以不受影响）。
        List<GpuParticles2D> moved = new();
        foreach (GpuParticles2D source in CollectParticles(template))
        {
            Node parent = source.GetParent();
            parent?.RemoveChild(source);
            source.SelfModulate = Tint;
            particlesContainer.AddChild(source);
            moved.Add(source);
        }

        template.QueueFree();

        if (moved.Count == 0)
        {
            return;
        }

        // 容器靠这个数组来 Restart()，不填就会空转。
        Array<GpuParticles2D> array = new();
        foreach (GpuParticles2D particle in moved)
        {
            array.Add(particle);
        }

        ParticlesField!.SetValue(particlesContainer, array);
    }

    private static IEnumerable<GpuParticles2D> CollectParticles(Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is GpuParticles2D particle)
            {
                yield return particle;
            }

            foreach (GpuParticles2D nested in CollectParticles(child))
            {
                yield return nested;
            }
        }
    }
}

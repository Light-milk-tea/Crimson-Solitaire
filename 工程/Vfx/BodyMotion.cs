using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.TestSupport;

namespace CrimsonSolitaire.Vfx;

/// <summary>
/// 明日方舟的骨骼没有受击动作，增益招式多半也没有。这里用整体位移和提亮补上反馈。
/// 只动 Visuals 的位置和颜色，不碰缩放和骨骼动画，所以不会打断正在播的动作。
/// </summary>
internal static class BodyMotion
{
    private sealed record Running(Tween Tween, Color Tint);

    private static readonly Dictionary<ulong, Running> Active = [];

    private static readonly Color HitFlash = new(1.9f, 1.55f, 1.5f);

    private static readonly Color CastGlow = new(1.45f, 1.25f, 1.05f);

    /// <summary>被打中：向后一仰，闪一下，再弹回来。伤害占生命越多，退得越远。</summary>
    public static void Flinch(Creature creature, int damage)
    {
        float share = damage / (float)Math.Max(creature.MaxHp, 1);
        float push = Mathf.Lerp(10f, 34f, Mathf.Clamp(share * 4f, 0f, 1f));
        Play(creature, (visuals, tint, tween) =>
        {
            visuals.Modulate = Lit(tint, HitFlash);
            tween.TweenProperty(visuals, "position", new Vector2(push, 0f), 0.05).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(visuals, "position", Vector2.Zero, 0.24).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.Parallel().TweenProperty(visuals, "modulate", tint, 0.18);
        });
    }

    /// <summary>蓄力、格挡、增益：先沉一下，再抬起来，同时亮一下。</summary>
    public static void Cast(Creature creature)
    {
        Play(creature, (visuals, tint, tween) =>
        {
            tween.TweenProperty(visuals, "position", new Vector2(0f, 6f), 0.10).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(visuals, "position", new Vector2(0f, -16f), 0.16).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.Parallel().TweenProperty(visuals, "modulate", Lit(tint, CastGlow), 0.16);
            tween.TweenProperty(visuals, "position", Vector2.Zero, 0.22).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tween.Parallel().TweenProperty(visuals, "modulate", tint, 0.28);
        });
    }

    private static Color Lit(Color tint, Color light) => new(tint.R * light.R, tint.G * light.G, tint.B * light.B, tint.A);

    private static void Play(Creature creature, Action<NCreatureVisuals, Color, Tween> build)
    {
        if (TestMode.IsOn || !creature.IsAlive)
        {
            return;
        }

        try
        {
            NCreature? node = creature.GetCreatureNode();
            if (node == null || !GodotObject.IsInstanceValid(node) || !node.IsInsideTree())
            {
                return;
            }

            NCreatureVisuals visuals = node.Visuals;
            ulong id = visuals.GetInstanceId();
            Color tint = visuals.Modulate;
            if (Active.Remove(id, out Running? previous))
            {
                // 连击时上一下还没播完，颜色正亮着，要用它开始前的颜色当基准。
                previous.Tween.Kill();
                tint = previous.Tint;
            }

            visuals.Position = Vector2.Zero;
            visuals.Modulate = tint;
            Tween tween = visuals.CreateTween();
            Active[id] = new Running(tween, tint);
            build(visuals, tint, tween);
            tween.TweenCallback(Callable.From(() => { Active.Remove(id); }));
        }
        catch (Exception exception)
        {
            Log.Warn($"[CrimsonSolitaire] 动作反馈播放失败：{exception.Message}");
        }
    }
}

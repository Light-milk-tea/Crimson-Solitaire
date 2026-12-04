using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CrimsonSolitaire.Monsters;

/// <summary>
/// 每个动作打中人的时刻，取自骨骼里的 OnAttack 事件，伤害数字按它弹出。
/// 原动作太长的，用 Rate 加快，或者用 From 跳过开头不动的那一段。
/// </summary>
internal static class HitTimes
{
    internal readonly record struct Timing(float Hit, float Rate = 1f, float From = 0f)
    {
        public float Delay => (Hit - From) / Rate;

        public bool Retimed => Rate != 1f || From > 0f;
    }

    private static readonly Dictionary<string, Timing> Table = new()
    {
        ["nameless_knight/Attack"] = new(0.43f),
        ["training_pincerbeast/Attack"] = new(0.57f),
        ["howling_apprentice/Attack"] = new(0.47f),
        ["bloodboil_apprentice/Attack"] = new(1f, 1.4f),
        ["bloodboil_elite/Attack"] = new(1f, 1.4f),
        ["bloodboil_elite/Frenzy"] = new(1f, 1.2f),
        ["sicilian/Attack"] = new(0.37f),
        ["bruiser/Attack"] = new(0.13f),
        ["veteran_bruiser/Attack"] = new(0.13f),
        ["winter_hound/Attack"] = new(0.53f),
        ["mortar_gunner/Attack"] = new(0.53f),
        ["colossus/Attack"] = new(2.77f, 2f),
        ["colossus/Skill"] = new(1.07f),
        ["w_mercenary_boss/Attack"] = new(0.3f),
        ["w_mercenary_boss/Skill"] = new(3.8f, 1.3f, 2.5f),
        ["tiacauh_champion/Attack"] = new(1.07f, 1.4f, 0.2f),
        ["icefield_caster/Attack"] = new(0.97f, 1.3f),
        ["icefield_berserker/Attack"] = new(0.9f, 1.2f),
        ["imperial_forerunner/Attack"] = new(0.33f),
        ["riftbeast_matriarch/Attack"] = new(0.4f),
        ["winterwisp_shaman/Attack"] = new(0.3f),
        ["jet/Attack"] = new(0.7f),
        ["jet/Land"] = new(1f, 1.3f),

        ["fistblade/Attack"] = new(0.57f),
        ["laughing_audience/Attack"] = new(0.43f),
        ["phalanx/Attack"] = new(0.6f),
        ["prisoner/Attack"] = new(0.43f),
        ["archer_prisoner/Attack"] = new(0.93f),
        ["boxer_prisoner/Attack"] = new(0.2f),
        ["strong_prisoner/Attack"] = new(0.5f),
        ["wizard_prisoner/Attack"] = new(0.57f),
        ["dublinn_hound/Attack"] = new(0.6f),
        ["dublinn_guard/Attack"] = new(0.47f),
        ["dublinn_evocator/Attack"] = new(0.77f),
        ["dublinn_flyer/Attack"] = new(0.47f),
        ["bully/Attack"] = new(0.33f),
        ["gravestone/Attack"] = new(0.77f),
        ["gravestone/RiseHit"] = new(0.77f),
        ["rat_king/Skill1"] = new(1.97f, 1.6f),
        ["rat_king/Skill2"] = new(0.67f),
        ["frost_stag/Attack"] = new(0.43f),
        ["wandering_puppet/Attack"] = new(1f, 1.2f),
        ["the_abandoned/Attack"] = new(0.83f),
        ["the_abandoned/Flurry"] = new(0.43f),

        ["ominous_shade/Attack"] = new(0.37f),
        ["sarkaz_sentry/Attack"] = new(0.4f),
        ["smasher/Attack"] = new(0.93f),
        ["theater_assembly/Attack"] = new(1.27f, 1.3f),
        ["jesselton/Attack"] = new(0.93f),
        ["jesselton/Kill"] = new(0.57f),
        ["jesselton/Lunge"] = new(0.37f),
        ["sad_lock/Attack"] = new(1f),
        ["sad_lock/Toll"] = new(5.13f, 1f, 3.9f),
        ["mouthpiece/Attack"] = new(0.77f),
        ["announcer/Attack"] = new(0.77f),
        ["lucien/Attack"] = new(0.4f),
        ["lucien/Skill"] = new(0.5f),
        ["crimson_singer/Attack"] = new(0.47f),
        ["playwright/Attack"] = new(1.6f, 1.5f),
        ["playwright/Skill1"] = new(2.33f, 1.8f),
        ["playwright/Skill2"] = new(1f)
    };

    public static Timing? Find(string scene, string trigger) =>
        Table.TryGetValue($"{scene}/{trigger}", out Timing timing) ? timing : null;

    /// <summary>动作刚触发后调用，改它的播放速度和起点。</summary>
    public static void Retime(Creature creature, Timing timing)
    {
        if (!timing.Retimed)
        {
            return;
        }

        try
        {
            MegaSprite? body = creature.GetCreatureNode()?.Visuals.SpineBody;
            using MegaTrackEntry? entry = body?.GetAnimationState().GetCurrent(0);
            if (entry == null)
            {
                return;
            }

            entry.SetTimeScale(timing.Rate);
            if (timing.From > 0f)
            {
                entry.SetTrackTime(timing.From);
            }
        }
        catch (Exception exception)
        {
            Log.Warn($"[CrimsonSolitaire] 调整动作速度失败：{exception.Message}");
        }
    }
}

using System.Collections.Generic;

namespace CrimsonSolitaire.Vfx;

// 每只怪打中人时用哪个官方特效。有专属特效的用专属的，没有的挑武器和气质相符的。
// 新名字要同时写进 tools/effects.json，再运行 tools/client_vfx.py build。
internal static class HitEffects
{
    private static readonly Dictionary<string, string> ByScene = new()
    {
        // 官方专属
        ["ghost"] = "ghost_attack_01_hit",
        ["ghost_leader"] = "ghost_attack_01_hit",
        ["colossus"] = "rockman_attack_01_hit",
        ["rat_king"] = "mousek_attack_01_hit",
        ["bully"] = "traink_attack_01_hit",
        ["the_abandoned"] = "axetro_attack_01_hit",
        ["smasher"] = "hammer_attack_01_hit",
        ["sarkaz_centurion"] = "demonk_attack_01_hit",
        ["sarkaz_lancer"] = "dlancer_attack_01_hit",
        ["sarkaz_hexblade"] = "dmgswd_attack_01_hit",
        ["sarkaz_grudge"] = "dbskar_attack_01_hit",
        ["laughing_audience"] = "csaudc_attack_01_hit",
        ["lucien"] = "phatom_skill_02_hit",
        ["ominous_shade"] = "phatom_attack_01_hit",

        // 借用
        ["wandering_puppet"] = "cello_attack_hit_01",
        ["crimson_singer"] = "phonor_attack_hit",
        ["theater_assembly"] = "ines_attack_hit_01",
        ["mouthpiece"] = "common_darkdamage_hit",
        ["announcer"] = "mrogue_attack_01_hit",
        ["playwright"] = "scave_attack_01_hit",
        ["jesselton"] = "dekght_2_attack_01_hit",
        ["sarkaz_sentry"] = "ines_attack_hit_01",
        ["avenger"] = "ines_attack_hit_01",
        ["sad_lock"] = "savage_attack_01_hit",
        ["gravestone"] = "savage_attack_01_hit",
        ["bruiser"] = "wildmn_attack_01_hit",
        ["veteran_bruiser"] = "wildmn_attack_01_hit",
        ["boxer_prisoner"] = "wildmn_attack_01_hit",
        ["strong_prisoner"] = "savage_attack_01_hit",
        ["dublinn_guard"] = "savage_attack_01_hit",
        ["wizard_prisoner"] = "vigil_attack_hit",
        ["dublinn_evocator"] = "reed2_attack_hit",
        ["sicilian"] = "snhunt_attack_01_hit",
        ["phalanx"] = "snhunt_attack_01_hit",
        ["bloodboil_elite"] = "axetro_attack_01_hit"
    };

    // 招式自己指定了特效就用招式的；写的是通用特效时，先看怪物，再看武器音效。
    public static string Pick(string scene, string effect, string? sfx)
    {
        if (effect is not ("common_enemy_hit_01" or "common_hit_01" or "common_magic_hit_01_m"))
        {
            return effect;
        }

        if (ByScene.TryGetValue(scene, out string? own))
        {
            return own;
        }

        return sfx switch
        {
            "e_imp_sword_n" or "e_imp_sword_h" => "crowns_attack_01_hit",
            "e_imp_general_w" or "e_atk_gopro_1" or "e_imp_katar_n" => "sotidm_attack_01_hit",
            "e_imp_arrow_n" => "sotisp_attack_01_hit",
            "e_imp_grenade_n" => "mocock_attack_01_hit",
            "e_imp_mortar_n" => "mortar_attack_01_hit",
            _ => effect
        };
    }
}

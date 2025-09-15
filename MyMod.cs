// Copyright (C)
// See LICENSE file for extended copyright information.
// This file is part of the repository from .

using ModShardLauncher;
using ModShardLauncher.Mods;

namespace BetterEnchantments;
public class BetterEnchantments : Mod
{
    public override string Author => "Aracor";
    public override string Name => "Better Enchantments";
    public override string Description => "Customize the number and strength of enchantments for all item rarities.";
    public override string Version => "28.1.3"; 
    public override string TargetVersion => "0.8.2.10";

    public override void PatchMod()
    {
        Msl.AddMenu("Better Enchantments", new UIComponent[] {
            new(name: "Min Strength % ", associatedGlobal: "BE_MinStrength", UIComponentType.Slider, (0, 200), 100),
            new(name: "Max Strength % ", associatedGlobal: "BE_MaxStrength", UIComponentType.Slider, (0, 400), 150),
            new(name: "[Cursed] Strength x", associatedGlobal: "BE_CursedStrengthMult", UIComponentType.Slider, (0, 400), 130),
            new(name: "Uncommon Item Chance %", associatedGlobal: "BE_UncommonChance", UIComponentType.Slider, (0, 100), 15),
            new(name: "Rare Item Chance %", associatedGlobal: "BE_RareChance", UIComponentType.Slider, (0, 100), 5),
            new(name: "Epic Item Chance %", associatedGlobal: "BE_EpicChance", UIComponentType.Slider, (0, 100), 2),
            new(name: "Cursed Item Chance %", associatedGlobal: "BE_CursedChance", UIComponentType.Slider, (0, 100), 10),
            new(name: "[Uncommon] Min ", associatedGlobal: "BE_UncommonMin", UIComponentType.Slider, (1, 10), 1),
            new(name: "[Uncommon] Max ", associatedGlobal: "BE_UncommonMax", UIComponentType.Slider, (1, 10), 3),
            new(name: "[Uncommon] Roll %", associatedGlobal: "BE_UncommonRoll", UIComponentType.Slider, (0, 100), 40),
            new(name: "[Rare] Min ", associatedGlobal: "BE_RareMin", UIComponentType.Slider, (1, 10), 2),
            new(name: "[Rare] Max ", associatedGlobal: "BE_RareMax", UIComponentType.Slider, (1, 10), 4),
            new(name: "[Rare] Roll %", associatedGlobal: "BE_RareRoll", UIComponentType.Slider, (0, 100), 50),
            new(name: "[Cursed] Min ", associatedGlobal: "BE_CurseMin", UIComponentType.Slider, (1, 10), 2),
            new(name: "[Cursed] Max ", associatedGlobal: "BE_CurseMax", UIComponentType.Slider, (1, 10), 4),
            new(name: "[Cursed] Roll %", associatedGlobal: "BE_CurseRoll", UIComponentType.Slider, (0, 100), 60),
            new(name: "[Epic] Min ", associatedGlobal: "BE_EpicMin", UIComponentType.Slider, (1, 10), 3),
            new(name: "[Epic] Max ", associatedGlobal: "BE_EpicMax", UIComponentType.Slider, (1, 10), 5),
            new(name: "[Epic] Roll %", associatedGlobal: "BE_EpicRoll", UIComponentType.Slider, (0, 100), 70),
            new(name: "[Unique] Min Enchants", associatedGlobal: "BE_UniqueMin", UIComponentType.Slider, (0, 10), 1),
            new(name: "[Unique] Max Enchants", associatedGlobal: "BE_UniqueMax", UIComponentType.Slider, (0, 10), 2),
            new(name: "[Unique] Roll Chance %", associatedGlobal: "BE_UniqueRoll", UIComponentType.Slider, (0, 100), 25),
            new(name: "Enchant Unique Items?", associatedGlobal: "BE_AllowUniqueEnchant", UIComponentType.Slider, (0, 1), 1), // 0=No, 1=Yes
        });

        // --- PATCH 1: Enchantment Strength (This works) ---
        string kCurseStartAnchor = "if (quality == Curse)";
        string kCurseEndAnchor = "var X = random_range(5, 10)";
        string newKCurseLogic = "       if (quality == Curse)\n            k_curse = global.BE_CursedStrengthMult / 100.0;\n        else\n            k_curse = 1;\n        k_curse *= (random_range(global.BE_MinStrength, global.BE_MaxStrength) / 100.0);\n        var X = random_range(5, 10);";
        Msl.LoadGML("gml_GlobalScript_scr_weapon_generation_prefix_search")
           .MatchFromUntil(kCurseStartAnchor, kCurseEndAnchor)
           .ReplaceBy(newKCurseLogic).Peek()
           .Save();

        // --- PATCH 2: Configurable Quality Rolls ---
        string newQualityLogic = "            quality = Common;\n            if (scr_chance_value(global.BE_UncommonChance, 1))\n                quality = Uncommon;\n            if (scr_chance_value(global.BE_RareChance, 1))\n                quality = Rare;\n            if (scr_chance_value(global.BE_EpicChance, 1))\n                quality = Epic;";
        Msl.LoadGML("gml_GlobalScript_scr_weapon_generation")
           .MatchFromUntil("quality = Common", "quality = Rare")
           .ReplaceBy(newQualityLogic).Peek()
           .Save();

        // --- PATCH 3: Configurable Curse Chance (with Epics) ---
        string newCursingLogic = "            if (quality == Uncommon || quality == Rare || quality == Epic)\n            {\n                if (scr_chance_value(global.BE_CursedChance, 1))\n                    quality = Curse;\n            }";
        Msl.LoadGML("gml_GlobalScript_scr_weapon_generation")
           .MatchFromUntil("if (quality == Uncommon || quality == Rare)", "}")
           .ReplaceBy(newCursingLogic).Peek()
           .Save();

        // --- PATCH 4: Enchantment Count Logic ---
        string switchStartAnchor = "switch quality";
        string switchEndAnchor = "n = 0";
        string newCasesLogic = @"        switch (quality)
        {
            case Common:
                identified = true;
                break;
            case Uncommon:
                var num_enchants = global.BE_UncommonMin;
                for (var i = global.BE_UncommonMin; i < global.BE_UncommonMax; i++) { if (scr_chance_value(global.BE_UncommonRoll)) num_enchants++; }
                repeat (num_enchants) { if (scr_chance_value(50)) common_chars += 1; else rare_chars += 1; }
                identified = false;
                break;
            case Rare:
                var num_enchants = global.BE_RareMin;
                for (var i = global.BE_RareMin; i < global.BE_RareMax; i++) { if (scr_chance_value(global.BE_RareRoll)) num_enchants++; }
                repeat (num_enchants) { if (scr_chance_value(50)) common_chars += 1; else rare_chars += 1; }
                identified = false;
                break;
            case Curse:
                var num_enchants = global.BE_CurseMin;
                for (var i = global.BE_CurseMin; i < global.BE_CurseMax; i++) { if (scr_chance_value(global.BE_CurseRoll)) num_enchants++; }
                repeat (num_enchants) { if (scr_chance_value(50)) common_chars += 1; else rare_chars += 1; }
                identified = false;
                break;
            case Epic:
                var num_enchants = global.BE_EpicMin;
                for (var i = global.BE_EpicMin; i < global.BE_EpicMax; i++) { if (scr_chance_value(global.BE_EpicRoll)) num_enchants++; }
                repeat (num_enchants) { if (scr_chance_value(50)) common_chars += 1; else rare_chars += 1; }
                identified = false;
                break;
            case Unique:
                var num_enchants = global.BE_UniqueMin;
                for (var i = global.BE_UniqueMin; i < global.BE_UniqueMax; i++) { if (scr_chance_value(global.BE_UniqueRoll)) num_enchants++; }
                repeat (num_enchants) { if (scr_chance_value(50)) common_chars += 1; else rare_chars += 1; }
                identified = true;
                break;
        }
        n = 0;";
        Msl.LoadGML("gml_GlobalScript_scr_weapon_generation")
           .MatchFromUntil(switchStartAnchor, switchEndAnchor)
           .ReplaceBy(newCasesLogic).Peek()
           .Save();
// --- PATCH 5: Allow ONLY Unique Enchanting ---
        string enchantStartAnchor = "with (o_inv_slot)";
        string enchantEndAnchor = "image_alpha = 0.25";
        // This new logic only removes the Unique check when the setting is enabled. Cursed items are always blocked.
        string newEnchantLogic = @"    with (o_inv_slot)
    {
        if (global.BE_AllowUniqueEnchant == 1)
        {
            if (owner.object_index != o_trade_inventory && is_weapon && ds_map_find_value_ext(data, ""identified"", false) && !ds_map_find_value_ext(data, ""is_cursed"", true))
                image_alpha = 1;
            else
                image_alpha = 0.25;
        }
        else
        {
            if (owner.object_index != o_trade_inventory && is_weapon && ds_map_find_value_ext(data, ""identified"", false) && !ds_map_find_value_ext(data, ""is_cursed"", true) && ds_map_find_value_ext(data, ""quality"", -4) != 6)
                image_alpha = 1;
            else
                image_alpha = 0.25;
        }";
        Msl.LoadGML("gml_Object_o_skill_enchantment_Other_20")
           .MatchFromUntil(enchantStartAnchor, enchantEndAnchor)
           .ReplaceBy(newEnchantLogic)
           .Save();
    }
}
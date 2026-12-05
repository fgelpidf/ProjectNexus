using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Which assets fill each role of the cinematic demo scene, and which roles are still empty.</summary>
    public static class DemoManifest
    {
        /// <summary>Marks a role the project builds itself, with no external file.</summary>
        public const string Generated = "generated";

        public static readonly string[] Roles =
            { "Corridor", "Props", "Weapon", "Hands", "Robot", "Smoke", "Sparks", "Materials" };

        private const string Corridor = "Assets/ThirdParty/ModularSciFiCorridor/Prefabs/";
        private const string Kit = "Assets/ThirdParty/ModularKit/Prefabs/";

        public static IReadOnlyDictionary<string, string[]> Default => new Dictionary<string, string[]>
        {
            ["Corridor"] = new[]
            {
                Corridor + "Starter/Profile1.prefab", Corridor + "Starter/ProfileDoor.prefab",
                Corridor + "Floor2.prefab", Corridor + "Wall12.prefab",
                Kit + "Wall_Simple_01.prefab", Kit + "Roof_02.prefab",
            },
            ["Props"] = new[] { Corridor + "Box1.prefab", Corridor + "Box3.prefab", Kit + "Fan_01.prefab" },
            ["Weapon"] = new[] { "Assets/ThirdParty/EasyFpsArt/Model_Animations_Textures/main character/FPS_Character.fbx" },
            ["Hands"] = new[] { "Assets/ThirdParty/EasyFpsArt/Model_Animations_Textures/main character/FPS_Character.fbx" },
            ["Robot"] = new[]
            {
                "Assets/ThirdParty/MechRobot/Prefabs/Mech/P_ISO_Mech.prefab",
                "Assets/ThirdParty/SentryRobot/Prefabs/SentryRobot.prefab",
            },
            ["Smoke"] = new[] { Generated },
            ["Sparks"] = new[] { Generated },
            ["Materials"] = new[] { Generated },
        };

        public static List<string> MissingSlots() => MissingSlots(Default);

        /// <summary>A role is missing when none of its files can be loaded.</summary>
        public static List<string> MissingSlots(IReadOnlyDictionary<string, string[]> slots) => slots
            .Where(slot => !slot.Value.Any(path => path == Generated || AssetDatabase.LoadAssetAtPath<GameObject>(path) != null))
            .Select(slot => slot.Key)
            .ToList();
    }
}

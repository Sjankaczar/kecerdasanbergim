#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using MonsterConqueror.PCG;

namespace MonsterConqueror.EditorTools
{
    /// <summary>
    /// Repairs a missing imported-model reference in the Goblin biome resource config.
    /// Runs once after editor startup/import and is also available from the Tools menu.
    /// </summary>
    [InitializeOnLoad]
    public static class GoblinBossHouseConfigRepair
    {
        private const string ConfigPath = "Assets/Resources/GoblinBiomeConfig.asset";
        private const string ModelPath = "Assets/Prefabs/Biomes/Goblin/Settlements/GoblinBossHouse.fbx";

        static GoblinBossHouseConfigRepair()
        {
            EditorApplication.delayCall += RepairIfNeeded;
        }

        [MenuItem("Tools/Monster Conqueror/Repair Goblin Boss House Reference")]
        private static void RepairFromMenu()
        {
            RepairIfNeeded(true);
        }

        private static void RepairIfNeeded()
        {
            RepairIfNeeded(false);
        }

        private static void RepairIfNeeded(bool forceLog)
        {
            GoblinBiomeConfig config = AssetDatabase.LoadAssetAtPath<GoblinBiomeConfig>(ConfigPath);
            if (config == null)
            {
                Debug.LogError($"[GoblinHouseConfigRepair] Could not load config at '{ConfigPath}'.");
                return;
            }

            if (config.chieftainHouse != null)
            {
                if (forceLog)
                    Debug.Log($"[GoblinHouseConfigRepair] Reference is already assigned: " +
                        AssetDatabase.GetAssetPath(config.chieftainHouse));
                return;
            }

            GameObject importedModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (importedModel == null)
            {
                Debug.LogError($"[GoblinHouseConfigRepair] Could not load the FBX root GameObject at '{ModelPath}'. " +
                    "Check that Unity has finished importing the model.");
                return;
            }

            config.chieftainHouse = importedModel;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log($"[GoblinHouseConfigRepair] Assigned '{importedModel.name}' from '{ModelPath}' " +
                $"to {ConfigPath} and saved the config asset.");
        }
    }
}
#endif

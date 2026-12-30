using System.Text;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Runtime diagnostics for the unique Goblin boss house created by WorldBuilder.
    /// Reports whether it exists under the generated level and whether it has visible renderers.
    /// </summary>
    public static class GoblinBossHouseSpawnAudit
    {
        private const string SpawnedObjectName = "Goblin_Boss_House";

        public static void Run(WorldFeatures features, GoblinBiomeConfig biome, Transform generatedRoot)
        {
            if (generatedRoot == null)
            {
                Debug.LogError("[GoblinHouseAudit] World generation finished without a generated root to inspect.");
                return;
            }

            GameObject foundHouse = FindByName(generatedRoot, SpawnedObjectName);
            if (foundHouse == null)
            {
                Debug.LogError($"[GoblinHouseAudit] NOT FOUND under '{generatedRoot.name}'. " +
                    BuildMissingReason(features, biome));
                return;
            }

            Renderer[] renderers = foundHouse.GetComponentsInChildren<Renderer>(true);
            int enabledRendererCount = 0;
            Bounds combinedBounds = default;
            bool hasBounds = false;
            StringBuilder rendererInfo = new StringBuilder();
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                bool visible = renderer.enabled && renderer.gameObject.activeInHierarchy;
                if (visible)
                {
                    enabledRendererCount++;
                    if (!hasBounds)
                    {
                        combinedBounds = renderer.bounds;
                        hasBounds = true;
                    }
                    else combinedBounds.Encapsulate(renderer.bounds);
                }

                if (rendererInfo.Length > 0) rendererInfo.Append("; ");
                rendererInfo.Append(renderer.name)
                    .Append(" [enabled=").Append(renderer.enabled)
                    .Append(", active=").Append(renderer.gameObject.activeInHierarchy)
                    .Append(", materialCount=").Append(renderer.sharedMaterials.Length).Append(']');
            }

            string boundsText = hasBounds
                ? $"center={combinedBounds.center}, size={combinedBounds.size}, min={combinedBounds.min}, max={combinedBounds.max}"
                : "no enabled active renderer bounds";

            if (!foundHouse.activeInHierarchy)
            {
                Debug.LogError($"[GoblinHouseAudit] FOUND but inactive in hierarchy. path={GetPath(foundHouse.transform)}");
            }
            else if (enabledRendererCount == 0)
            {
                int meshFilters = foundHouse.GetComponentsInChildren<MeshFilter>(true).Length;
                int skinnedMeshes = foundHouse.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
                Debug.LogError($"[GoblinHouseAudit] SPAWNED but has no active enabled Renderer. " +
                    $"meshFilters={meshFilters}, skinnedRenderers={skinnedMeshes}, renderers=[{rendererInfo}]");
            }
            else
            {
                Debug.Log($"[GoblinHouseAudit] SPAWNED and renderable. path={GetPath(foundHouse.transform)}, " +
                    $"position={foundHouse.transform.position}, scale={foundHouse.transform.lossyScale}, " +
                    $"renderers={enabledRendererCount}/{renderers.Length}, bounds({boundsText}), " +
                    $"parts=[{rendererInfo}]");
            }
        }

        private static string BuildMissingReason(WorldFeatures features, GoblinBiomeConfig biome)
        {
            if (biome == null) return "GoblinBiomeConfig was null.";
            if (!biome.enabled) return "Goblin biome is disabled in GoblinBiomeConfig.";
            if (biome.chieftainHouse == null) return "chieftainHouse prefab reference is null.";
            if (features == null) return "WorldFeatures was null.";
            if (features.goblinBossHouseRadiusTiles <= 0f)
                return $"boss house placement was gated off because goblinBossHouseRadiusTiles={features.goblinBossHouseRadiusTiles:F2}.";

            bool hasTerritoryVillage = false;
            foreach (VillageData village in features.villages)
            {
                if (village.areaId == biome.territoryAreaId)
                {
                    hasTerritoryVillage = true;
                    break;
                }
            }

            if (!hasTerritoryVillage)
                return $"No village exists for Goblin territory areaId={biome.territoryAreaId}; villages={features.villages.Count}.";
            if (features.goblinHouseCells == null || features.goblinHouseCells.Count == 0)
                return "Goblin village layout supplied no house cells.";
            return $"A Goblin house cell was available ({features.goblinHouseCells.Count} total), but the boss house was not instantiated or was renamed/destroyed afterwards. Check preceding WorldBuilder errors/warnings.";
        }

        private static GameObject FindByName(Transform root, string targetName)
        {
            if (root.name == targetName) return root.gameObject;
            for (int i = 0; i < root.childCount; i++)
            {
                GameObject found = FindByName(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static string GetPath(Transform target)
        {
            string path = target.name;
            while (target.parent != null)
            {
                target = target.parent;
                path = target.name + "/" + path;
            }
            return path;
        }
    }
}

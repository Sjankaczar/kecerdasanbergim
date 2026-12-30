using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Menentukan jenis permukaan/material tanah untuk setiap cell di peta.
    /// </summary>
    public enum TerrainSurfaceType
    {
        Area1Ground = 0, // Tanah area 1
        Area2Ground = 1, // Tanah area 2
        Area3Ground = 2, // Tanah area 3
        ForestGround = 3, // Tanah kawasan hutan (seragam di ketiga area)
        PathGround = 4    // Tanah jalan setapak (seragam di ketiga area)
    }

    /// <summary>
    /// Data lengkap satu desa.
    /// </summary>
    [System.Serializable]
    public class VillageData
    {
        public int areaId;
        public Vector2Int center;
        public float radius;
        public List<Vector2Int> buildingPositions = new List<Vector2Int>();
    }

    /// <summary>
    /// Satu kawasan rumah goblin yang dipagari melingkar dan melingkupi beberapa rumah.
    /// </summary>
    [System.Serializable]
    public class GoblinFenceCompound
    {
        public Vector2 center;
        public float radiusTiles;
        public List<Vector2Int> houseCells = new List<Vector2Int>();
    }

    /// <summary>
    /// Data satu posko penjagaan.
    /// </summary>
    [System.Serializable]
    public class OutpostData
    {
        public int areaId;
        public Vector2Int position;
        public List<Vector3> fencePositions = new List<Vector3>();
        public List<Quaternion> fenceRotations = new List<Quaternion>();
        public Vector2 entranceDirection = Vector2.down;
    }

    /// <summary>
    /// Wadah seluruh fitur yang berhasil ditempatkan di dunia.
    /// </summary>
    public class WorldFeatures
    {
        public List<VillageData> villages = new List<VillageData>();
        public List<OutpostData> outposts = new List<OutpostData>();
        public HashSet<Vector2Int> forestCells = new HashSet<Vector2Int>();
        public HashSet<Vector2Int> blockedForestSpawnCells = new HashSet<Vector2Int>();
        public HashSet<Vector2Int> pathCells = new HashSet<Vector2Int>();
        public bool hasGoblinArena;
        public Vector3 goblinArenaBossPosition;
        public bool hasFungiArena;
        public Vector3 fungiArenaBossPosition;
        public bool goblinArenaSitePlaced;
        public Vector2Int goblinArenaCell;
        public RectInt goblinArenaFootprintTiles;
        public Vector2Int goblinArenaRampFootCell;
        public bool goblinArenaRampFootSet;
        public List<Vector2Int> goblinHouseCells = new List<Vector2Int>();
        public float goblinHouseRadiusTiles = 2.3f;
        public float goblinBossHouseRadiusTiles;
        public List<GoblinFenceCompound> goblinFenceCompounds = new List<GoblinFenceCompound>();

        public bool IsInsideGoblinArenaFootprint(int x, int z) =>
            goblinArenaSitePlaced && x >= goblinArenaFootprintTiles.xMin && x < goblinArenaFootprintTiles.xMax &&
            z >= goblinArenaFootprintTiles.yMin && z < goblinArenaFootprintTiles.yMax;

        public float DistanceToGoblinArenaFootprint(float x, float z)
        {
            if (!goblinArenaSitePlaced)
                return float.MaxValue;
            float minX = goblinArenaFootprintTiles.xMin;
            float maxX = goblinArenaFootprintTiles.xMax - 1;
            float minZ = goblinArenaFootprintTiles.yMin;
            float maxZ = goblinArenaFootprintTiles.yMax - 1;
            float dx = x < minX ? minX - x : x > maxX ? x - maxX : 0f;
            float dz = z < minZ ? minZ - z : z > maxZ ? z - maxZ : 0f;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>
        /// Rangkaian garis tengah jalan kontinu (polylines) untuk evaluasi jarak kurva halus tanpa pixel kotak-kotak.
        /// </summary>
        public List<List<Vector2>> roadPolylines = new List<List<Vector2>>();

        /// <summary>
        /// Mengecek apakah suatu titik koordinat kontinu berada di atas jalan setapak berdasarkan radius jalan.
        /// Menghasilkan tepian jalan yang melengkung mulus alami.
        /// </summary>
        public bool IsPointOnRoad(Vector2 point, float roadRadius)
        {
            float radiusSq = roadRadius * roadRadius;

            for (int r = 0; r < roadPolylines.Count; r++)
            {
                List<Vector2> polyline = roadPolylines[r];
                for (int i = 0; i < polyline.Count - 1; i++)
                {
                    float dSq = DistanceSqToSegment(point, polyline[i], polyline[i + 1]);
                    if (dSq <= radiusSq)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public float DistanceToNearestRoad(Vector2 point)
        {
            float bestSq = float.MaxValue;
            for (int r = 0; r < roadPolylines.Count; r++)
            {
                List<Vector2> polyline = roadPolylines[r];
                for (int i = 0; i < polyline.Count - 1; i++)
                {
                    float dSq = DistanceSqToSegment(point, polyline[i], polyline[i + 1]);
                    if (dSq < bestSq) bestSq = dSq;
                }
            }
            return bestSq == float.MaxValue ? float.MaxValue : Mathf.Sqrt(bestSq);
        }

        public Vector2 NearestRoadPoint(Vector2 point)
        {
            float bestSq = float.MaxValue;
            Vector2 bestPoint = point;
            for (int r = 0; r < roadPolylines.Count; r++)
            {
                List<Vector2> polyline = roadPolylines[r];
                for (int i = 0; i < polyline.Count - 1; i++)
                {
                    Vector2 a = polyline[i];
                    Vector2 ab = polyline[i + 1] - a;
                    float lenSq = ab.sqrMagnitude;
                    float t = lenSq < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(point - a, ab) / lenSq);
                    Vector2 proj = a + ab * t;
                    float dSq = (point - proj).sqrMagnitude;
                    if (dSq < bestSq)
                    {
                        bestSq = dSq;
                        bestPoint = proj;
                    }
                }
            }
            return bestPoint;
        }

        private static float DistanceSqToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return (p - a).sqrMagnitude;

            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 projection = a + t * ab;
            return (p - projection).sqrMagnitude;
        }
    }
}

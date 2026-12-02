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
    /// Data satu posko penjagaan.
    /// </summary>
    [System.Serializable]
    public class OutpostData
    {
        public int areaId;
        public Vector2Int position;
        public List<Vector3> fencePositions = new List<Vector3>();
        public List<Quaternion> fenceRotations = new List<Quaternion>();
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

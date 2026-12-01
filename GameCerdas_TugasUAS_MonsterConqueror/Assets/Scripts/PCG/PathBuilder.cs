using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    /// <summary>
    /// Membangun jaringan jalan menggunakan algoritma A* Pathfinding:
    /// 1. Sirkuit jalan segitiga yang menghubungkan ketiga desa secara langsung (Desa 1 <-> 2, 2 <-> 3, 3 <-> 1).
    /// 2. Jalan cabang dari tiap posko penjagaan ke jaringan jalan terdekat.
    /// 3. Menghasilkan polyline kurva halus (Chaikin smoothing) agar jalan tidak membentuk tangga/pixel kotak-kotak.
    /// </summary>
    public static class PathBuilder
    {
        private class Node : IComparable<Node>
        {
            public Vector2Int pos;
            public float gCost;
            public float hCost;
            public float FCost => gCost + hCost;
            public Node parent;

            public int CompareTo(Node other)
            {
                int compare = FCost.CompareTo(other.FCost);
                if (compare == 0)
                {
                    compare = hCost.CompareTo(other.hCost);
                }
                return compare;
            }
        }

        public static void BuildPaths(
            WorldFeatures features,
            float[,] heightmap,
            WorldConfig config)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);

            features.roadPolylines.Clear();
            features.pathCells.Clear();

            // ==========================================
            // 1. JALAN UTAMA SEGITIGA (3 DESA SALING TERHUBUNG)
            // ==========================================
            if (features.villages.Count >= 3)
            {
                Vector2Int v0 = features.villages[0].center;
                Vector2Int v1 = features.villages[1].center;
                Vector2Int v2 = features.villages[2].center;

                // Hubungkan 0 <-> 1
                CarveAStarPath(v0, v1, features, heightmap, config, width, height);
                // Hubungkan 1 <-> 2
                CarveAStarPath(v1, v2, features, heightmap, config, width, height);
                // Hubungkan 2 <-> 0 (menutup segitiga, Area 1 bisa langsung ke Area 3!)
                CarveAStarPath(v2, v0, features, heightmap, config, width, height);
            }
            else if (features.villages.Count == 2)
            {
                CarveAStarPath(features.villages[0].center, features.villages[1].center, features, heightmap, config, width, height);
            }

            // ==========================================
            // 2. JALAN CABANG DARI POSKO KE JALAN UTAMA
            // ==========================================
            foreach (OutpostData outpost in features.outposts)
            {
                Vector2Int start = outpost.position;
                Vector2Int target = FindClosestPathCellOrVillage(start, features);

                if (start != target)
                {
                    CarveAStarPath(start, target, features, heightmap, config, width, height);
                }
            }
        }

        private static Vector2Int FindClosestPathCellOrVillage(Vector2Int from, WorldFeatures features)
        {
            float minDistSq = float.MaxValue;
            Vector2Int bestTarget = from;

            foreach (Vector2Int p in features.pathCells)
            {
                float d = (from - p).sqrMagnitude;
                if (d < minDistSq)
                {
                    minDistSq = d;
                    bestTarget = p;
                }
            }

            if (minDistSq > 100000f)
            {
                foreach (VillageData v in features.villages)
                {
                    float d = (from - v.center).sqrMagnitude;
                    if (d < minDistSq)
                    {
                        minDistSq = d;
                        bestTarget = v.center;
                    }
                }
            }

            return bestTarget;
        }

        private static void CarveAStarPath(
            Vector2Int start,
            Vector2Int goal,
            WorldFeatures features,
            float[,] heightmap,
            WorldConfig config,
            int width,
            int height)
        {
            List<Vector2Int> path = FindPathAStar(start, goal, features, heightmap, config, width, height);
            if (path == null || path.Count == 0) return;

            // 1. Buat kurva halus menggunakan Chaikin algorithm agar jalan melengkung alami
            List<Vector2> smoothPolyline = SmoothPathWithChaikin(path, 2);
            features.roadPolylines.Add(smoothPolyline);

            // 2. Tandai sel pathCells untuk perataan heightmap dan pembersihan hutan
            int brushRadius = Mathf.Max(1, Mathf.RoundToInt(config.pathWidth));
            float brushRadiusSq = brushRadius * brushRadius;

            foreach (Vector2Int p in path)
            {
                for (int dz = -brushRadius; dz <= brushRadius; dz++)
                {
                    for (int dx = -brushRadius; dx <= brushRadius; dx++)
                    {
                        if (dx * dx + dz * dz <= brushRadiusSq)
                        {
                            int px = p.x + dx;
                            int pz = p.y + dz;

                            if (px >= 0 && px < width && pz >= 0 && pz < height)
                            {
                                Vector2Int cell = new Vector2Int(px, pz);
                                features.pathCells.Add(cell);
                                features.forestCells.Remove(cell);
                            }
                        }
                    }
                }
            }
        }

        private static List<Vector2> SmoothPathWithChaikin(List<Vector2Int> rawPath, int iterations)
        {
            List<Vector2> points = new List<Vector2>();
            for (int i = 0; i < rawPath.Count; i++)
            {
                points.Add(new Vector2(rawPath[i].x, rawPath[i].y));
            }

            if (points.Count <= 2) return points;

            for (int iter = 0; iter < iterations; iter++)
            {
                List<Vector2> smoothed = new List<Vector2>();
                smoothed.Add(points[0]);

                for (int i = 0; i < points.Count - 1; i++)
                {
                    Vector2 p0 = points[i];
                    Vector2 p1 = points[i + 1];

                    Vector2 q = Vector2.Lerp(p0, p1, 0.25f);
                    Vector2 r = Vector2.Lerp(p0, p1, 0.75f);

                    smoothed.Add(q);
                    smoothed.Add(r);
                }

                smoothed.Add(points[points.Count - 1]);
                points = smoothed;
            }

            return points;
        }

        private static List<Vector2Int> FindPathAStar(
            Vector2Int start,
            Vector2Int goal,
            WorldFeatures features,
            float[,] heightmap,
            WorldConfig config,
            int width,
            int height)
        {
            Dictionary<Vector2Int, Node> allNodes = new Dictionary<Vector2Int, Node>();
            SortedSet<Node> openSet = new SortedSet<Node>();
            HashSet<Vector2Int> closedSet = new HashSet<Vector2Int>();

            Node startNode = new Node
            {
                pos = start,
                gCost = 0f,
                hCost = Vector2Int.Distance(start, goal)
            };

            allNodes[start] = startNode;
            openSet.Add(startNode);

            Vector2Int[] neighbors = new Vector2Int[]
            {
                new Vector2Int(1, 0),
                new Vector2Int(-1, 0),
                new Vector2Int(0, 1),
                new Vector2Int(0, -1),
                new Vector2Int(1, 1),
                new Vector2Int(1, -1),
                new Vector2Int(-1, 1),
                new Vector2Int(-1, -1)
            };

            int maxSteps = 10000;
            int steps = 0;

            while (openSet.Count > 0 && steps++ < maxSteps)
            {
                Node current = openSet.Min;
                openSet.Remove(current);

                if (current.pos == goal)
                {
                    return RetracePath(current);
                }

                closedSet.Add(current.pos);

                for (int i = 0; i < neighbors.Length; i++)
                {
                    Vector2Int nextPos = current.pos + neighbors[i];

                    if (nextPos.x < 1 || nextPos.x >= width - 1 || nextPos.y < 1 || nextPos.y >= height - 1)
                    {
                        continue;
                    }

                    if (closedSet.Contains(nextPos)) continue;

                    float distStep = (neighbors[i].x != 0 && neighbors[i].y != 0) ? 1.414f : 1.0f;
                    float hDelta = Mathf.Abs(heightmap[nextPos.x, nextPos.y] - heightmap[current.pos.x, current.pos.y]);
                    float slopeCost = hDelta * hDelta * config.pathSlopePenalty;

                    float terrainCost = 1.0f;
                    if (features.forestCells.Contains(nextPos))
                    {
                        terrainCost = config.pathForestPenalty;
                    }
                    else if (features.pathCells.Contains(nextPos))
                    {
                        terrainCost = 0.5f;
                    }

                    float newGCost = current.gCost + (distStep * terrainCost) + slopeCost;

                    if (!allNodes.TryGetValue(nextPos, out Node neighborNode))
                    {
                        neighborNode = new Node
                        {
                            pos = nextPos,
                            gCost = float.MaxValue,
                            hCost = Vector2Int.Distance(nextPos, goal)
                        };
                        allNodes[nextPos] = neighborNode;
                    }

                    if (newGCost < neighborNode.gCost)
                    {
                        openSet.Remove(neighborNode);
                        neighborNode.gCost = newGCost;
                        neighborNode.parent = current;
                        openSet.Add(neighborNode);
                    }
                }
            }

            float closestDist = float.MaxValue;
            Node bestFallback = startNode;
            foreach (Node n in allNodes.Values)
            {
                float d = Vector2Int.Distance(n.pos, goal);
                if (d < closestDist)
                {
                    closestDist = d;
                    bestFallback = n;
                }
            }

            return RetracePath(bestFallback);
        }

        private static List<Vector2Int> RetracePath(Node endNode)
        {
            List<Vector2Int> path = new List<Vector2Int>();
            Node curr = endNode;
            while (curr != null)
            {
                path.Add(curr.pos);
                curr = curr.parent;
            }
            path.Reverse();
            return path;
        }
    }
}

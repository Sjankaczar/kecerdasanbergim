using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    // The tower uses one mesh with a submesh for each color in the biome palette.
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class LoveBombWatchtower : MonoBehaviour
    {
        private enum Finish { Wood, Stone, Roof, Heart, Leaf, Light, RoofShadow, RoofEdge, Rock }

        [SerializeField] private Material surface;
        [SerializeField] private Color foliage = new Color(0.3882353f, 0.654902f, 0.1215686f);

        private Mesh mesh;

        private void OnEnable()
        {
            if (surface == null)
                return;

            var model = new TowerMesh();
            BuildStonework(model);
            BuildRoofAndTrim(model);
            BuildOrnaments(model);
            BuildGardenBase(model);

            mesh = model.CreateMesh();
            mesh.hideFlags = HideFlags.HideAndDontSave;
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = GetComponent<MeshRenderer>();
            Color[] colors =
            {
                new Color(0.24f, 0.10f, 0.19f),
                surface.color,
                // Roof swatches 6, 5 and 7 of LoveBombCottage_Palette.
                new Color32(237, 101, 148, 255),
                new Color(0.85f, 0.04f, 0.22f),
                foliage,
                new Color(1f, 0.78f, 0.35f),
                new Color32(193, 59, 101, 255),
                new Color32(255, 133, 173, 255),
                new Color(0.68f, 0.56f, 0.48f)
            };
            var materials = new Material[colors.Length];
            for (int i = 0; i < materials.Length; i++)
                materials[i] = surface;
            renderer.sharedMaterials = materials;
            var properties = new MaterialPropertyBlock();
            for (int i = 0; i < colors.Length; i++)
            {
                properties.SetColor("_BaseColor", colors[i]);
                renderer.SetPropertyBlock(properties, i);
            }
        }

        private void OnDisable()
        {
            if (mesh == null) return;
            GetComponent<MeshFilter>().sharedMesh = null;
            if (Application.IsPlaying(gameObject))
                Destroy(mesh);
            else
                DestroyImmediate(mesh);
        }

        private static void BuildStonework(TowerMesh model)
        {
            model.Band(Finish.Wood, -0.18f, 0.78f, 4.5f, 0.50f);
            model.Band(Finish.Stone, -0.18f, 0.86f, 0.30f, 0.77f);
            for (int row = 0; row < 12; row++)
            {
                float y = 0.28f + row * 0.35f;
                float radius = Mathf.Lerp(0.78f, 0.54f, row / 11f);
                model.Band(Finish.Stone, y, radius, y + 0.32f, radius - 0.017f,
                    yaw: row % 2 == 0 ? 0f : Mathf.PI / 12f, seams: true);
            }

            model.Band(Finish.Wood, 4.29f, 0.56f, 4.66f, 1.10f);
            model.Band(Finish.Stone, 4.66f, 1.12f, 4.79f, 1.12f);
            model.Band(Finish.Wood, 4.79f, 1.06f, 5.09f, 1.06f);
            model.Band(Finish.Stone, 5.09f, 1.11f, 5.20f, 1.11f);
            model.Band(Finish.Stone, 5.18f, 0.83f, 6.15f, 0.77f, seams: true);
        }

        private static void BuildRoofAndTrim(TowerMesh model)
        {
            model.Band(Finish.Wood, 6.08f, 1.18f, 6.21f, 1.25f);
            BuildShingledRoof(model, Vector3.zero, 6.20f, 1.36f, 0.32f, 5);

            Vector3 turret = new Vector3(-1.01f, 0f, -0.25f);
            model.Band(Finish.Wood, 5.72f, 0.16f, 6.28f, 0.31f, turret);
            model.Band(Finish.Stone, 6.28f, 0.31f, 6.39f, 0.34f, turret);
            model.Band(Finish.Light, 6.39f, 0.24f, 6.85f, 0.24f, turret);
            for (int side = 0; side < 6; side++)
            {
                float angle = side * Mathf.PI / 3f;
                Vector3 frame = turret + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.24f;
                model.Band(Finish.Wood, 6.38f, 0.027f, 6.86f, 0.027f, frame);
            }
            model.Band(Finish.Wood, 6.84f, 0.35f, 6.93f, 0.39f, turret);
            BuildShingledRoof(model, turret, 6.92f, 0.44f, 0.19f, 3);
            model.Band(Finish.Light, 7.47f, 0.053f, 7.65f, 0.012f, turret);

            Vector3 chimney = new Vector3(0.82f, 0f, 0.3f);
            for (int row = 0; row < 5; row++)
            {
                float y = 6.08f + row * 0.20f;
                model.Band(Finish.Stone, y, 0.22f, y + 0.188f, 0.22f, chimney, row * 0.26f, true);
            }
            model.Band(Finish.Wood, 7.04f, 0.22f, 7.15f, 0.29f, chimney);
            model.Band(Finish.Stone, 7.15f, 0.29f, 7.23f, 0.25f, chimney);
            model.Band(Finish.Wood, 7.23f, 0.14f, 7.24f, 0.14f, chimney);

            model.Heart(Finish.Light, new Vector3(0f, 8.13f, 0f), 0.40f, 0f);
            model.Heart(Finish.Heart, new Vector3(0f, 8.13f, -0.012f), 0.31f, 0f);
            model.Heart(Finish.Heart, new Vector3(0f, 8.13f, 0.012f), 0.31f, 0f);
            for (int panel = 0; panel < 12; panel++)
            {
                float angle = panel * Mathf.PI / 6f + Mathf.PI / 12f;
                Vector3 face = new Vector3(Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
                model.Heart(Finish.RoofEdge, face * 1.075f + Vector3.up * 4.94f, 0.32f, angle);
                model.Heart(Finish.Heart, face * 1.083f + Vector3.up * 4.94f, 0.25f, angle);
            }

            for (int side = 0; side < 4; side++)
            {
                float angle = side * Mathf.PI / 2f;
                Vector3 face = new Vector3(Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
                model.Arch(Finish.Wood, face * 0.83f + Vector3.up * 5.28f, angle, 0.28f, 0.45f);
                model.Heart(Finish.Light, face * 0.87f + Vector3.up * 5.67f, 0.40f, angle);
                model.Heart(Finish.Heart, face * 0.88f + Vector3.up * 5.67f, 0.18f, angle);

                Vector3 lantern = face * 0.84f;
                model.Band(Finish.Wood, 4.05f, 0.12f, 4.13f, 0.19f, lantern);
                model.Band(Finish.Light, 4.13f, 0.14f, 4.36f, 0.15f, lantern);
                model.Band(Finish.Wood, 4.36f, 0.19f, 4.49f, 0.08f, lantern);
            }
        }

        private static void BuildShingledRoof(TowerMesh model, Vector3 offset, float y, float radius, float rise, int courses)
        {
            model.Band(Finish.RoofShadow, y - 0.04f, radius * 0.97f, y, radius, offset);
            for (int tier = 0; tier < courses; tier++)
            {
                float r0 = radius * Mathf.Pow(1f - (float)tier / courses, 1.55f);
                float r1 = radius * Mathf.Pow(1f - (float)(tier + 1) / courses, 1.55f);
                model.ShingleCourse(y + tier * rise, r0, rise, Mathf.Max(0.014f, r1),
                    offset, (tier % 2) * Mathf.PI / 12f);
            }
        }

        private static void BuildGardenBase(TowerMesh model)
        {
            model.Band(Finish.Leaf, -0.18f, 1.14f, 0.035f, 1.02f);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 2f * Mathf.PI / 9f;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 rock = radial * 0.94f;
                model.Band(Finish.Rock, -0.055f, 0.22f, 0.14f + i % 3 * 0.045f, 0.13f, rock, angle);
                Vector3 flower = rock + radial * 0.13f + Vector3.up * 0.12f;
                model.Leaf(flower, radial * 0.16f + Vector3.up * 0.09f, radial);
                model.Heart(Finish.RoofEdge, flower + Vector3.up * 0.13f, 0.19f, angle + Mathf.PI / 2f);
            }
        }
        private static void BuildOrnaments(TowerMesh model)
        {
            for (int step = 0; step < 32; step++)
            {
                float t = step / 31f;
                float angle = 0.2f + t * 10.4f;
                Vector3 outward = new Vector3(Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
                Vector3 tangent = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 center = outward * Mathf.Lerp(0.81f, 0.57f, t) + Vector3.up * (0.34f + t * 3.93f);
                Vector3 leafDirection = tangent * (step % 2 == 0 ? 0.18f : -0.18f) + Vector3.up * 0.15f;
                model.Leaf(center, leafDirection, outward);
                if (step % 4 == 0)
                {
                    model.Heart(Finish.Roof, center + outward * 0.03f, 0.25f, angle);
                    model.Heart(Finish.Heart, center + outward * 0.045f, 0.15f, angle);
                }
            }
        }

        private sealed class TowerMesh
        {
            private const int Sides = 12;
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int>[] indices =
            {
                new List<int>(), new List<int>(), new List<int>(),
                new List<int>(), new List<int>(), new List<int>(),
                new List<int>(), new List<int>(), new List<int>()
            };

            public void Band(Finish finish, float y0, float r0, float y1, float r1,
                Vector3 offset = default, float yaw = 0f, bool seams = false)
            {
                float slice = 2f * Mathf.PI / Sides;
                float gap = seams ? 0.017f : 0f;
                for (int side = 0; side < Sides; side++)
                {
                    float a = yaw + slice * side + gap;
                    float b = yaw + slice * (side + 1) - gap;
                    Vector3 lowerA = RingPoint(y0, r0, a) + offset;
                    Vector3 lowerB = RingPoint(y0, r0, b) + offset;
                    Vector3 upperA = RingPoint(y1, r1, a) + offset;
                    Vector3 upperB = RingPoint(y1, r1, b) + offset;
                    Triangle(finish, lowerA, upperA, upperB);
                    Triangle(finish, lowerA, upperB, lowerB);
                    Triangle(finish, offset + Vector3.up * y1, upperB, upperA);
                    Triangle(finish, offset + Vector3.up * y0, lowerA, lowerB);
                }
            }

            public void ShingleCourse(float y, float r0, float rise, float r1, Vector3 offset, float yaw)
            {
                const float slice = 2f * Mathf.PI / Sides;
                for (int i = 0; i < Sides; i++)
                {
                    float a = yaw + i * slice;
                    float b = a + slice;
                    Vector3 lowerA = offset + RingPoint(y + rise * 0.14f, r0 * 0.98f, a);
                    Vector3 lowerB = offset + RingPoint(y + rise * 0.14f, r0 * 0.98f, b);
                    Vector3 lip = offset + RingPoint(y - rise * 0.16f, r0 * 1.025f, (a + b) * 0.5f);
                    Vector3 upperA = offset + RingPoint(y + rise, r1 * 0.97f, a);
                    Vector3 upperB = offset + RingPoint(y + rise, r1 * 0.97f, b);
                    Triangle(Finish.Roof, lowerA, upperA, lip);
                    Triangle(Finish.Roof, lip, upperA, upperB);
                    Triangle(Finish.Roof, lip, upperB, lowerB);
                    Triangle(Finish.RoofEdge, lowerA, lip, offset + RingPoint(y, r0 * 0.92f, (a + b) * 0.5f));
                    Triangle(Finish.RoofEdge, lip, lowerB, offset + RingPoint(y, r0 * 0.92f, (a + b) * 0.5f));
                }
            }

            public void Arch(Finish finish, Vector3 center, float angle, float width, float height)
            {
                Vector3 right = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * width;
                Vector3 sillA = center - right;
                Vector3 sillB = center + right;
                Vector3 shoulder = center + Vector3.up * height;
                Triangle(finish, sillA, shoulder + right, sillB);
                Triangle(finish, sillA, shoulder - right, shoulder + right);
                for (int i = 0; i < 12; i++)
                {
                    float a = Mathf.PI * i / 12f;
                    float b = Mathf.PI * (i + 1) / 12f;
                    Vector3 edgeA = shoulder + right * Mathf.Cos(a) + Vector3.up * (width * Mathf.Sin(a));
                    Vector3 edgeB = shoulder + right * Mathf.Cos(b) + Vector3.up * (width * Mathf.Sin(b));
                    Triangle(finish, shoulder, edgeB, edgeA);
                }
            }
            public void Heart(Finish finish, Vector3 center, float size, float angle)
            {
                const int points = 24;
                Vector3 right = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                for (int i = 0; i < points; i++)
                {
                    Vector3 a = HeartPoint(i * (2f * Mathf.PI / points));
                    Vector3 b = HeartPoint((i + 1) * (2f * Mathf.PI / points));
                    Triangle(finish, center, a, b);
                    Triangle(finish, center, b, a);
                }

                Vector3 HeartPoint(float t)
                {
                    float sin = Mathf.Sin(t);
                    float x = 16f * sin * sin * sin;
                    float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) -
                        2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                    return center + (right * x + Vector3.up * (y + 2f)) * (size / 32f);
                }
            }

            public void Leaf(Vector3 position, Vector3 direction, Vector3 outward)
            {
                Vector3 tip = position + direction;
                Vector3 middle = position + direction * 0.48f + outward * 0.06f;
                Vector3 width = Vector3.Cross(direction.normalized, outward) * 0.075f;
                Triangle(Finish.Leaf, position, middle + width, tip);
                Triangle(Finish.Leaf, position, tip, middle - width);
                Triangle(Finish.Leaf, tip, middle + width, position);
                Triangle(Finish.Leaf, middle - width, tip, position);
            }

            public Mesh CreateMesh()
            {
                var result = new Mesh { name = "Love Bomb Watchtower", subMeshCount = indices.Length };
                result.SetVertices(vertices);
                for (int i = 0; i < indices.Length; i++)
                    result.SetTriangles(indices[i], i, false);
                result.RecalculateNormals();
                result.RecalculateBounds();
                return result;
            }

            private void Triangle(Finish finish, Vector3 a, Vector3 b, Vector3 c)
            {
                List<int> triangles = indices[(int)finish];
                triangles.Add(vertices.Count);
                triangles.Add(vertices.Count + 1);
                triangles.Add(vertices.Count + 2);
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
            }

            private static Vector3 RingPoint(float height, float radius, float angle)
            {
                return new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            }
        }
    }
}

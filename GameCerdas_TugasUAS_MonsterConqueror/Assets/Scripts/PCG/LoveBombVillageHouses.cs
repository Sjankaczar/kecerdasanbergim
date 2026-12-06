using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    public sealed class LoveBombVillageHouses : MonoBehaviour
    {
        private enum Paint
        {
            Cream, Stone, Wood, LightWood, DarkWood, Rose, Pink, LightPink,
            Bronze, Glass, Glow, Leaf, YoungLeaf, Smoke, Count
        }

        private static readonly Color32[] Palette =
        {
            new Color32(255, 219, 179, 255), new Color32(223, 172, 133, 255),
            new Color32(148, 82, 48, 255), new Color32(189, 115, 65, 255),
            new Color32(98, 53, 38, 255), new Color32(193, 59, 101, 255),
            new Color32(237, 101, 148, 255), new Color32(255, 133, 173, 255),
            new Color32(139, 82, 35, 255), new Color32(255, 185, 77, 255),
            new Color32(255, 232, 152, 255), new Color32(98, 146, 38, 255),
            new Color32(153, 189, 53, 255), new Color32(255, 202, 222, 255)
        };

        private static readonly Vector2[] HeartOutline =
        {
            new Vector2(0f, 0.21f), new Vector2(0.18f, 0.41f), new Vector2(0.38f, 0.43f),
            new Vector2(0.49f, 0.28f), new Vector2(0.48f, 0.08f), new Vector2(0.31f, -0.16f),
            new Vector2(0f, -0.43f), new Vector2(-0.31f, -0.16f), new Vector2(-0.48f, 0.08f),
            new Vector2(-0.49f, 0.28f), new Vector2(-0.38f, 0.43f), new Vector2(-0.18f, 0.41f)
        };

        private Mesh mesh;
        private Material material;
        private Texture2D paletteTexture;
        private Texture2D emissionTexture;

        public void AddHouse(int number, Vector3 position, Quaternion rotation, float scale)
        {
            if (mesh == null)
                BuildAssets();

            var house = new GameObject($"Love_Bomb_Cottage_{number}");
            house.transform.SetParent(transform, false);
            house.transform.SetPositionAndRotation(position, rotation);
            house.transform.localScale = Vector3.one * scale;
            house.AddComponent<MeshFilter>().sharedMesh = mesh;
            house.AddComponent<MeshRenderer>().sharedMaterial = material;
            BoxCollider walls = house.AddComponent<BoxCollider>();
            walls.center = new Vector3(0f, 1.07f, 0f);
            walls.size = new Vector3(3.24f, 2.34f, 2.87f);
        }

        private void BuildAssets()
        {
            var model = new HouseMesh();
            model.Box(new Vector3(0f, 1.10f, 0f), new Vector3(3.24f, 2.30f, 2.86f), Paint.Cream);
            model.Box(new Vector3(0f, 0.04f, 0f), new Vector3(3.38f, 0.36f, 3.00f), Paint.Stone);
            model.Box(new Vector3(0f, 0.06f, 1.71f), new Vector3(1.43f, 0.18f, 0.54f), Paint.Stone);
            model.Box(new Vector3(0f, 0.14f, 1.58f), new Vector3(1.31f, 0.18f, 0.44f), Paint.LightWood);
            BuildRoof(model);
            BuildFacade(model);
            BuildDormer(model);

            model.Box(new Vector3(-0.88f, 3.40f, -0.66f), new Vector3(0.40f, 1.06f, 0.44f), Paint.Cream);
            model.Box(new Vector3(-0.88f, 3.74f, -0.66f), new Vector3(0.45f, 0.08f, 0.49f), Paint.Stone);
            model.Box(new Vector3(-0.88f, 3.97f, -0.66f), new Vector3(0.57f, 0.19f, 0.60f), Paint.LightWood);
            model.Heart(new Vector3(-0.80f, 4.35f, -0.66f), 0.62f, 0.17f, Paint.Smoke);

            mesh = model.ToMesh();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            material = new Material(shader) { name = "Love Bomb Cottage Palette" };
            paletteTexture = MakePalette(false);
            emissionTexture = MakePalette(true);
            material.mainTexture = paletteTexture;
            material.SetFloat("_Smoothness", 0.19f);
            material.SetTexture("_EmissionMap", emissionTexture);
            material.SetColor("_EmissionColor", Color.white);
            material.EnableKeyword("_EMISSION");
        }

        private static Texture2D MakePalette(bool emission)
        {
            var texture = new Texture2D(Palette.Length, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int i = 0; i < Palette.Length; i++)
            {
                Color color = Palette[i];
                if (emission)
                    color = i == (int)Paint.Glow || i == (int)Paint.Glass
                        ? new Color(0.57f, 0.32f, 0.09f) : Color.black;
                texture.SetPixel(i, 0, color);
            }
            texture.Apply(false, true);
            return texture;
        }

        private static Vector3 RoofPoint(float x, float z, float lift = 0f)
        {
            float side = Mathf.Clamp01(Mathf.Abs(x) / 2.02f);
            float curve = Mathf.SmoothStep(0f, 1f, side);
            return new Vector3(x, 3.74f - 1.59f * curve + 0.14f * Mathf.Pow(side, 6f)
                + 0.10f * Mathf.Cos(z * 1.8f) + lift, z);
        }

        private static void BuildRoof(HouseMesh model)
        {
            const float front = 1.78f;
            const int sections = 24;
            for (int s = 0; s < sections; s++)
            {
                float x0 = Mathf.Lerp(-2.02f, 2.02f, s / (float)sections);
                float x1 = Mathf.Lerp(-2.02f, 2.02f, (s + 1f) / sections);
                for (int segment = 0; segment < 12; segment++)
                {
                    float z0 = Mathf.Lerp(-front, front, segment / 12f);
                    float z1 = Mathf.Lerp(-front, front, (segment + 1f) / 12f);
                    model.Face(Vector3.up, Paint.Rose, RoofPoint(x0, z0), RoofPoint(x1, z0),
                        RoofPoint(x1, z1), RoofPoint(x0, z1));
                    model.Face(Vector3.down, Paint.DarkWood, RoofPoint(x0, z0, -0.13f), RoofPoint(x1, z0, -0.13f),
                        RoofPoint(x1, z1, -0.13f), RoofPoint(x0, z1, -0.13f));
                }
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float z = sign * front;
                    model.Face(Vector3.forward * sign, Paint.Pink, RoofPoint(x0, z, -0.15f),
                        RoofPoint(x1, z, -0.15f), RoofPoint(x1, z, 0.085f), RoofPoint(x0, z, 0.085f));
                    float wallX0 = Mathf.Clamp(x0, -1.62f, 1.62f);
                    float wallX1 = Mathf.Clamp(x1, -1.62f, 1.62f);
                    if (wallX1 > wallX0)
                    {
                        float wallZ = sign * 1.43f;
                        model.Face(Vector3.forward * sign, Paint.Cream,
                            new Vector3(wallX0, 2.21f, wallZ), new Vector3(wallX1, 2.21f, wallZ),
                            RoofPoint(wallX1, wallZ, -0.08f), RoofPoint(wallX0, wallZ, -0.08f));
                    }
                }
            }

            const int rows = 8;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int row = 0; row < rows; row++)
                {
                    float lower = sign * (2.01f - row * 0.25f);
                    float upper = sign * Mathf.Max(0f, Mathf.Abs(lower) - 0.29f);
                    for (int column = 0; column < 11; column++)
                    {
                        float z0 = Mathf.Max(-1.74f, -1.90f + column * 0.34f + (row % 2) * 0.17f);
                        float z1 = Mathf.Min(1.74f, -1.90f + (column + 1) * 0.34f + (row % 2) * 0.17f - 0.018f);
                        if (z1 - z0 < 0.05f)
                            continue;
                        Paint paint = (column + row * 3) % 5 == 0 ? Paint.LightPink : Paint.Pink;
                        model.Face(Vector3.up, paint, RoofPoint(upper, z0, 0.038f), RoofPoint(lower * 0.98f, z0, 0.067f),
                            RoofPoint(lower, Mathf.Lerp(z0, z1, 0.18f), 0.076f),
                            RoofPoint(lower, Mathf.Lerp(z0, z1, 0.82f), 0.076f),
                            RoofPoint(lower * 0.98f, z1, 0.067f), RoofPoint(upper, z1, 0.038f));
                    }
                }
                float edge = sign * 2.02f;
                for (int segment = 0; segment < 12; segment++)
                {
                    float z0 = Mathf.Lerp(-front, front, segment / 12f);
                    float z1 = Mathf.Lerp(-front, front, (segment + 1f) / 12f);
                    model.Face(Vector3.right * sign, Paint.Pink, RoofPoint(edge, z0, -0.13f),
                        RoofPoint(edge, z1, -0.13f), RoofPoint(edge, z1, 0.078f), RoofPoint(edge, z0, 0.078f));
                }
            }
        }

        private static void BuildDormer(HouseMesh model)
        {
            const float x = 1.20f;
            const float archBase = 3.29f;
            const float front = 0.99f;
            const float back = 0.05f;
            const float radius = 0.50f;
            model.Box(new Vector3(x, 3.02f, (front + back) * 0.5f),
                new Vector3(0.85f, 0.56f, front - back), Paint.Cream);
            model.Arch(new Vector3(x, 2.81f, front + 0.01f), Quaternion.identity, 0.86f, 0.88f, Paint.Cream);
            model.Arch(new Vector3(x, 2.81f, back), Quaternion.Euler(0f, 180f, 0f), 0.86f, 0.88f, Paint.Cream);
            AddWindow(model, new Vector3(x, 2.91f, front + 0.021f), Quaternion.identity, 0.51f);
            for (int i = 0; i < 12; i++)
            {
                float angle0 = Mathf.PI * i / 12f;
                float angle1 = Mathf.PI * (i + 1f) / 12f;
                Vector3 a = new Vector3(Mathf.Cos(angle0), Mathf.Sin(angle0), 0f);
                Vector3 b = new Vector3(Mathf.Cos(angle1), Mathf.Sin(angle1), 0f);
                Vector3 start = new Vector3(x, archBase, front + 0.065f);
                Vector3 end = new Vector3(x, archBase, back - 0.04f);
                model.Face(a + b, i % 3 == 0 ? Paint.LightPink : Paint.Pink, start + a * radius,
                    end + a * radius, end + b * radius, start + b * radius);
                model.Face(Vector3.forward, Paint.Pink, start + a * 0.41f,
                    start + a * radius, start + b * radius, start + b * 0.41f);
            }
        }

        private static void BuildFacade(HouseMesh model)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                model.Box(new Vector3(side * 1.46f, 1.20f, 1.46f), new Vector3(0.15f, 2.06f, 0.13f), Paint.Wood);
                model.Box(new Vector3(side * 1.60f, 1.19f, -1.34f), new Vector3(0.14f, 2.04f, 0.15f), Paint.Wood);
                Quaternion rotation = Quaternion.Euler(0f, side * 90f, 0f);
                AddWindow(model, new Vector3(side * 1.63f, 0.83f, 0.24f), rotation, 0.72f);
                AddWindow(model, new Vector3(side * 1.11f, 0.88f, 1.445f), Quaternion.identity, 0.52f);
                AddLantern(model, side * 0.78f);
            }
            AddWindow(model, new Vector3(-0.79f, 0.88f, -1.445f), Quaternion.Euler(0f, 180f, 0f), 0.64f);
            model.Box(new Vector3(0f, 2.23f, 1.45f), new Vector3(3.14f, 0.13f, 0.11f), Paint.Wood);
            model.Box(new Vector3(0f, 2.98f, 1.45f), new Vector3(0.12f, 1.27f, 0.12f), Paint.Wood);
            model.Arch(new Vector3(0f, 0.18f, 1.451f), Quaternion.identity, 1.33f, 2.03f, Paint.LightWood);
            model.Arch(new Vector3(0f, 0.22f, 1.473f), Quaternion.identity, 1.12f, 1.87f, Paint.DarkWood);
            model.Arch(new Vector3(0f, 0.24f, 1.490f), Quaternion.identity, 1.00f, 1.74f, Paint.Wood);
            for (int plank = -2; plank <= 2; plank++)
            {
                float x = plank * 0.165f;
                model.Box(new Vector3(x, 0.83f, 1.492f), new Vector3(0.022f, 1.18f, 0.016f), Paint.LightWood);
            }
            model.Box(new Vector3(0.35f, 0.83f, 1.54f), new Vector3(0.11f, 0.15f, 0.10f), Paint.Bronze);
            AddHeartWindow(model, new Vector3(0f, 1.49f, 1.52f), 0.47f, Paint.LightWood);
            AddHeartWindow(model, new Vector3(0f, 2.86f, 1.54f), 0.62f, Paint.Rose);
            model.Heart(new Vector3(0f, 2.23f, 1.56f), 0.25f, 0.04f, Paint.Pink);

            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int i = 0; i < 9; i++)
                {
                    float y = 0.28f + i * (sign < 0 ? 0.28f : 0.15f);
                    float x = sign * (1.19f + 0.12f * Mathf.Sin(i * 0.91f));
                    float nextX = sign * (1.19f + 0.12f * Mathf.Sin((i + 1) * 0.91f));
                    float nextY = y + (sign < 0 ? 0.28f : 0.15f);
                    model.Face(Vector3.forward, Paint.Leaf, new Vector3(x - 0.02f, y, 1.515f),
                        new Vector3(x + 0.02f, y, 1.515f), new Vector3(nextX + 0.02f, nextY, 1.515f),
                        new Vector3(nextX - 0.02f, nextY, 1.515f));
                    float reach = (i % 2 == 0 ? 1f : -1f) * 0.18f;
                    model.Face(Vector3.forward, i % 2 == 0 ? Paint.YoungLeaf : Paint.Leaf,
                        new Vector3(x, y, 1.53f), new Vector3(x + reach * 0.53f, y + 0.02f, 1.55f),
                        new Vector3(x + reach, y + 0.15f, 1.54f), new Vector3(x + reach * 0.37f, y + 0.12f, 1.55f));
                    if (i % 3 == 0)
                        model.Heart(new Vector3(x + reach, y + 0.18f, 1.55f), 0.19f, 0.025f, Paint.LightPink);
                }
            }
        }

        private static void AddWindow(HouseMesh model, Vector3 sill, Quaternion rotation, float width)
        {
            Vector3 forward = rotation * Vector3.forward;
            model.Arch(sill, rotation, width, width * 1.32f, Paint.Wood);
            model.Arch(sill + Vector3.up * (width * 0.09f) + forward * 0.018f,
                rotation, width * 0.77f, width * 1.10f, Paint.Glow);
            model.Box(sill + Vector3.up * (width * 0.56f) + forward * 0.038f,
                new Vector3(width * 0.067f, width * 0.95f, 0.035f), Paint.LightWood, rotation);
            model.Box(sill + Vector3.up * (width * 0.53f) + forward * 0.038f,
                new Vector3(width * 0.79f, width * 0.073f, 0.036f), Paint.LightWood, rotation);
            model.Box(sill + forward * 0.035f, new Vector3(width * 1.12f, 0.10f, 0.14f), Paint.LightWood, rotation);
        }

        private static void AddHeartWindow(HouseMesh model, Vector3 center, float width, Paint frame)
        {
            model.Heart(center, width, 0.040f, frame);
            model.Heart(center + Vector3.forward * 0.042f, width * 0.77f, 0.028f, Paint.Glow);
            model.Box(center + Vector3.forward * 0.075f, new Vector3(width * 0.062f, width * 0.60f, 0.026f), frame);
            model.Box(center + new Vector3(0f, width * 0.04f, 0.075f),
                new Vector3(width * 0.60f, width * 0.062f, 0.026f), frame);
        }

        private static void AddLantern(HouseMesh model, float x)
        {
            model.Box(new Vector3(x, 1.76f, 1.535f), new Vector3(0.10f, 0.22f, 0.11f), Paint.Bronze);
            model.Box(new Vector3(x, 1.78f, 1.69f), new Vector3(0.055f, 0.057f, 0.28f), Paint.Bronze);
            model.Box(new Vector3(x, 1.54f, 1.77f), new Vector3(0.175f, 0.23f, 0.16f), Paint.Glass);
            model.Box(new Vector3(x, 1.68f, 1.77f), new Vector3(0.22f, 0.07f, 0.21f), Paint.Bronze);
            model.Box(new Vector3(x, 1.40f, 1.77f), new Vector3(0.20f, 0.07f, 0.19f), Paint.Bronze);
            model.Heart(new Vector3(x, 1.54f, 1.853f), 0.105f, 0.012f, Paint.Glow);
        }

        private void OnDestroy()
        {
            if (Application.isPlaying)
            {
                Destroy(mesh);
                Destroy(material);
                Destroy(paletteTexture);
                Destroy(emissionTexture);
            }
            else
            {
                DestroyImmediate(mesh);
                DestroyImmediate(material);
                DestroyImmediate(paletteTexture);
                DestroyImmediate(emissionTexture);
            }
        }

        private sealed class HouseMesh
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();

            public void Face(Vector3 outward, Paint color, params Vector3[] perimeter)
            {
                int first = vertices.Count;
                Vector2 uv = new Vector2(((int)color + 0.5f) / (int)Paint.Count, 0.5f);
                foreach (Vector3 point in perimeter)
                {
                    vertices.Add(point);
                    uvs.Add(uv);
                }
                bool reverse = Vector3.Dot(Vector3.Cross(perimeter[1] - perimeter[0], perimeter[2] - perimeter[0]), outward) < 0f;
                for (int i = 1; i < perimeter.Length - 1; i++)
                {
                    triangles.Add(first);
                    triangles.Add(first + (reverse ? i + 1 : i));
                    triangles.Add(first + (reverse ? i : i + 1));
                }
            }

            public void Box(Vector3 center, Vector3 size, Paint color, Quaternion? rotation = null)
            {
                Quaternion orientation = rotation ?? Quaternion.identity;
                Vector3 x = orientation * Vector3.right * (size.x * 0.5f);
                Vector3 y = orientation * Vector3.up * (size.y * 0.5f);
                Vector3 z = orientation * Vector3.forward * (size.z * 0.5f);
                for (int side = -1; side <= 1; side += 2)
                {
                    BoxFace(center, x * side, z, y, color);
                    BoxFace(center, y * side, x, z, color);
                    BoxFace(center, z * side, x, y, color);
                }
            }

            private void BoxFace(Vector3 center, Vector3 normal, Vector3 a, Vector3 b, Paint color)
            {
                Vector3 face = center + normal;
                Face(normal, color, face - a - b, face + a - b, face + a + b, face - a + b);
            }

            public void Arch(Vector3 sill, Quaternion rotation, float width, float height, Paint color)
            {
                float radius = width * 0.5f;
                var perimeter = new Vector3[13];
                perimeter[0] = sill + rotation * (Vector3.left * radius);
                perimeter[1] = sill + rotation * (Vector3.right * radius);
                for (int i = 0; i <= 10; i++)
                {
                    float angle = Mathf.PI * i / 10f;
                    perimeter[i + 2] = sill + rotation * new Vector3(Mathf.Cos(angle) * radius,
                        height - radius + Mathf.Sin(angle) * radius, 0f);
                }
                Face(rotation * Vector3.forward, color, perimeter);
            }

            public void Heart(Vector3 center, float size, float depth, Paint color)
            {
                for (int i = 0; i < HeartOutline.Length; i++)
                {
                    Vector3 a = center + (Vector3)HeartOutline[i] * size;
                    Vector3 b = center + (Vector3)HeartOutline[(i + 1) % HeartOutline.Length] * size;
                    Face(Vector3.forward, color, center + Vector3.forward * depth, a, b);
                    Face(Vector3.back, color, center - Vector3.forward * depth, a, b);
                }
            }

            public Mesh ToMesh()
            {
                var result = new Mesh { name = "Love Bomb Cottage" };
                result.SetVertices(vertices);
                result.SetUVs(0, uvs);
                result.SetTriangles(triangles, 0);
                result.RecalculateNormals();
                return result;
            }
        }
    }
}

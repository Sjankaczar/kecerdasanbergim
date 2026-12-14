using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.PCG
{
    internal static class Canyon
    {
        public static void Build(int width, int height, float tile, float[,] map, Transform parent)
        {
            var rim = new GameObject("Canyon Rim");
            rim.transform.SetParent(parent, false);
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var indices = new List<int>();
            Color[] rock = { new Color32(79,48,48,255), new Color32(156,78,53,255),
                new Color32(211,129,79,255), new Color32(128,64,53,255),
                new Color32(225,157,95,255), new Color32(183,105,71,255) };
            int xmax = width - 2, zmax = height - 2;
            void Column(int x, int z)
            {
                Vector3 outward = new Vector3(x == 1 ? -1 : x == xmax ? 1 : 0, 0,
                    z == 1 ? -1 : z == zmax ? 1 : 0);
                Vector3 foot = new Vector3(x * tile, HeightmapGenerator.GetInterpolatedHeight(map,x,z), z * tile);
                float noise = Mathf.PerlinNoise(x * .12f, z * .12f);
                float peak = 6 + Mathf.Floor(noise * 7);
                float[] rises = { -3, 2, 2.4f, peak * .74f, peak, peak + .1f };
                float[] run = { 0, .25f, .8f, 1, 1.6f, 9 };
                for (int j = 0; j < rock.Length; j++)
                {
                    int i = vertices.Count;
                    vertices.Add(foot + outward * (run[j] + noise) + Vector3.up * rises[j]);
                    colors.Add(Color.Lerp(rock[j], Color.black, noise * .24f));
                    if (i < rock.Length || j == 0) continue;
                    int prev = i - rock.Length;
                    indices.AddRange(new[] { prev-1, i-1, i, prev-1, i, prev });
                }
            }
            for (int x=1; x<=xmax; x++) Column(x,1);
            for (int z=2; z<=zmax; z++) Column(xmax,z);
            for (int x=xmax-1; x>=1; x--) Column(x,zmax);
            for (int z=zmax-1; z>=1; z--) Column(1,z);
            var mesh = new Mesh { name = "Stratified sandstone", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            rim.AddComponent<MeshFilter>().sharedMesh = mesh;
            rim.AddComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            rim.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
    }
}

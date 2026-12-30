using UnityEngine;

namespace MonsterConqueror.AI
{
    // Cosmetic meshes only. Combat ranges and collision stay on the actor.
    internal static class CombatProps
    {
        private static Material rose, gold, plum, ice;
        private static Mesh blade;

        private static Material Tint(ref Material material, Color color)
        {
            if (!material)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader) { color = color };
                material.SetFloat("_Smoothness", .6f);
            }
            return material;
        }

        private static Material Gold => Tint(ref gold, new Color(1,.57f,.12f));
        private static Material Plum => Tint(ref plum, new Color(.23f,.075f,.2f));
        private static Material Rose => Tint(ref rose, new Color(.96f,.09f,.29f));
        private static Material Ice => Tint(ref ice, new Color(.45f,.91f,1));

        private static Transform Part(Transform parent, string name, Vector3 point, Vector3 size,
            Material material, Mesh mesh = null)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.layer = parent.gameObject.layer;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = point;
            var shape = mesh ? mesh : Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            part.transform.localScale = mesh ? size : size / shape.bounds.size.x;
            part.GetComponent<MeshFilter>().sharedMesh = shape;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        public static Transform Glove(Transform parent, int side)
        {
            var fist = new GameObject("Love Glove").transform;
            fist.SetParent(parent, false);
            Part(fist, "Cuff", new Vector3(0,0,-.38f), new Vector3(.82f,.8f,.46f), Plum);
            Part(fist, "Trim", new Vector3(0,0,-.26f), new Vector3(.92f,.89f,.24f), Gold);
            Part(fist, "Knuckles", Vector3.zero, new Vector3(1,1,.95f), Rose);
            Part(fist, "Thumb", new Vector3(-side*.36f,-.18f,.08f), new Vector3(.48f,.54f,.65f), Rose);
            for (int i=-1; i<=1; i+=2)
                Part(fist, "Heart", new Vector3(i*.09f,.03f,.46f), new Vector3(.24f,.42f,.09f), Gold)
                    .localRotation = Quaternion.Euler(0,0,-i*35);
            return fist;
        }

        public static Transform Sword(Transform hand, float worldHeight)
        {
            var grip = new GameObject("Frostfang").transform;
            grip.SetParent(hand, false);
            grip.localScale = Vector3.one * (worldHeight / Mathf.Abs(hand.lossyScale.y));
            Part(grip,"Hilt",Vector3.zero,new Vector3(.045f,.24f,.045f),Plum);
            Part(grip,"Pommel",Vector3.down*.105f,Vector3.one*.064f,Gold);
            Part(grip,"Guard",Vector3.up*.105f,new Vector3(.25f,.048f,.065f),Gold);
            Part(grip,"Ruby",Vector3.up*.11f,Vector3.one*.078f,Rose);
            if (!blade)
            {
                // Flat facets around a raised central ridge.
                Vector3[] outline = {new(-.04f,.12f,0),new(-.074f,.22f,0),new(-.044f,.53f,0),
                    new(0,.68f,0),new(.044f,.53f,0),new(.074f,.22f,0),new(.04f,.12f,0)};
                var points = new Vector3[outline.Length*6];
                var indices = new int[points.Length];
                for (int i=0; i<outline.Length; i++)
                {
                    int j=i*6;
                    points[j]=points[j+4]=outline[i];
                    points[j+1]=points[j+3]=outline[(i+1)%outline.Length];
                    points[j+2]=new Vector3(0,.24f,-.032f);
                    points[j+5]=new Vector3(0,.24f,.032f);
                }
                for(int i=0;i<indices.Length;i++) indices[i]=i;
                blade = new Mesh { name="Frostfang", vertices=points, triangles=indices };
                blade.RecalculateNormals();
            }
            Part(grip,"Crystal",Vector3.zero,Vector3.one,Ice,blade);
            return grip;
        }
    }
}

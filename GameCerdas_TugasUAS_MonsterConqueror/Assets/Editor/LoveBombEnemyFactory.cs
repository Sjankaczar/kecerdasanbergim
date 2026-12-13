using System.Collections.Generic;
using MonsterConqueror.PCG;
using MonsterConqueror.AI;
using UnityEditor;
using UnityEngine;

public class LoveBombEnemyFactory
{
    const string Folder = "Assets/Prefabs/Love Bomb Area/Elites";
    const int Rose=0, Pink=1, Plum=2, Gold=3, Ivory=4, Leaf=5, Light=6;
    readonly List<Vector3> vertices = new();
    readonly List<int>[] faces = new List<int>[7];
    readonly Material[] palette = new Material[7];

    [MenuItem("Monster Conqueror/Love Bomb/Generate Elite Enemies")]
    public static void Generate()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Prefabs/Love Bomb Area", "Elites");
        var config = AssetDatabase.LoadAssetAtPath<LoveBombBiomeConfig>("Assets/Resources/LoveBombBiomeConfig.asset");
        var builder = new LoveBombEnemyFactory();
        string[] colors = {"DA205F","FF799C","552342","FFB646","FFE1CD","82A62F","FFF1A9"};
        for (int i=0; i<colors.Length; i++)
        {
            builder.faces[i] = new();
            string path = $"{Folder}/{colors[i]}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                ColorUtility.TryParseHtmlString("#"+colors[i], out Color color);
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
                if (i == Light)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * 1.4f);
                }
                AssetDatabase.CreateAsset(mat,path);
            }
            builder.palette[i] = mat;
        }
        config.guardian = builder.Build(false);
        config.queen = builder.Build(true);
        AttachGait(config.smallMonster, "Kaki");
        AttachGait(config.mediumMonster, "Cylinder");
        LoveBombCourtFactory.Generate(config);
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
    }

    static void AttachGait(GameObject prefab, string legName)
    {
        string path = AssetDatabase.GetAssetPath(prefab);
        using var scope = new PrefabUtility.EditPrefabContentsScope(path);
        var root = scope.prefabContentsRoot;
        if (!root.TryGetComponent(out LoveBombMonsterGait gait))
            gait = root.AddComponent<LoveBombMonsterGait>();
        gait.legName = legName;
    }

    [MenuItem("Monster Conqueror/Love Bomb/Validate Monster Prefabs")]
    public static void Validate()
    {
        var config = AssetDatabase.LoadAssetAtPath<LoveBombBiomeConfig>("Assets/Resources/LoveBombBiomeConfig.asset");
        var tower = Object.Instantiate(config.watchtowerPrefab);
        float top = tower.GetComponent<Renderer>().bounds.max.y - tower.transform.position.y;
        Object.DestroyImmediate(tower);
        foreach (var prefab in new[] {config.smallMonster,config.mediumMonster,config.guardian,config.queen})
        {
            var clone = Object.Instantiate(prefab);
            try
            {
                var gait = clone.GetComponent<LoveBombMonsterGait>();
                gait.Configure(null,null);
                if (!gait.enabled)
                    throw new System.InvalidOperationException($"Missing feet on {prefab.name}");
                var bounds = clone.GetComponentInChildren<Renderer>().bounds;
                foreach (var renderer in clone.GetComponentsInChildren<Renderer>())
                    bounds.Encapsulate(renderer.bounds);
                Debug.Log($"Gait OK {prefab.name}, height {bounds.size.y:F3}, tower {top:F3}");
            }
            finally
            {
                Object.DestroyImmediate(clone);
            }
        }
    }

    // Bake rounded armor, tapered petals and faceted gems.
    void Part(int color,float x,float y,float z,float w,float h,float d,
        float tilt=0,float yaw=0,float taper=0,bool gem=false)
    {
        int sides = gem ? 5 : 12, rings = gem ? 2 : 8;
        var rotation = Quaternion.Euler(0,yaw,tilt);
        int start = vertices.Count;
        for (int j=0;j<=rings;j++)
        {
            float a = Mathf.PI*j/rings;
            float v = -Mathf.Cos(a), r = Mathf.Sin(a)*(1-taper*v);
            for (int i=0;i<sides;i++)
            {
                float b = 2*Mathf.PI*i/sides;
                vertices.Add(new Vector3(x,y,z)+rotation*new Vector3(w*r*Mathf.Cos(b),h*v,d*r*Mathf.Sin(b)));
                if (j==0) continue;
                int p=start+j*sides+i, q=start+j*sides+(i+1)%sides;
                if (j>1) faces[color].AddRange(new[]{p-sides,p,q-sides});
                if (j<rings) faces[color].AddRange(new[]{p,q,q-sides});
            }
        }
    }

    void Heart(float y,float z,float size,int color)
    {
        for (int s=-1;s<=1;s+=2)
            Part(color,s*.28f*size,y,z,.52f*size,.85f*size,.25f*size,-s*36,0,-.3f);
    }

    GameObject Build(bool queen)
    {
        var legs = new LoveBombEnemyFactory();
        for (int i=0; i<faces.Length; i++)
        {
            legs.faces[i] = new();
            legs.palette[i] = palette[i];
        }
        vertices.Clear();
        foreach (var f in faces) f.Clear();
        if (queen)
        {
            Part(Rose,0,1.57f,0,.37f,.56f,.28f);
            Part(Plum,0,2.22f,-.14f,.53f,.54f,.38f);
            Part(Ivory,0,2.23f,.12f,.44f,.4f,.37f);
            for (int i=0;i<12;i++)
            {
                float angle=i*30, x=Mathf.Sin(angle*Mathf.Deg2Rad), z=Mathf.Cos(angle*Mathf.Deg2Rad);
                Part(i%2==0?Rose:Pink,x*.57f,.82f,z*.48f,.14f,.72f,.26f,35,angle-90,.38f);
                Part(i%2==0?Pink:Ivory,x*.38f,1.02f,z*.33f,.12f,.41f,.2f,38,angle-90,.45f);
                Part(Rose,x*.34f,1.31f,z*.29f,.12f,.12f,.12f);
                Part(Pink,x*.39f,1.34f,z*.34f,.068f,.07f,.068f);
                Part(i%2==0?Rose:Pink,x*.49f,2.44f,z*.38f,.16f,.41f,.23f,-68,angle-90,.45f);
            }
            Part(Gold,0,2.71f,0,.34f,.11f,.29f);
            Part(Gold,0,2.87f,0,.15f,.29f,.13f,0,0,0,true);
            Heart(3,.11f,.14f,Rose);
        }
        else
        {
            Part(Plum,0,1,0,.79f,.7f,.5f);
            Part(Ivory,0,1.19f,.06f,.79f,.52f,.5f);
            Part(Rose,0,1.17f,.25f,.56f,.42f,.35f);
            Part(Plum,0,1.65f,.23f,.44f,.39f,.39f);
            Part(Pink,0,1.87f,.13f,.48f,.36f,.43f);
            Part(Rose,0,1.92f,.52f,.2f,.24f,.12f,0,0,0,true);
            Part(Pink,0,2.19f,-.26f,.23f,.42f,.23f,0,0,0,true);
        }
        for (int s=-1;s<=1;s+=2)
        {
            if (queen)
            {
                legs.Part(Ivory,s*.16f,.57f,0,.14f,.49f,.15f);
                legs.Part(Rose,s*.16f,.15f,.06f,.15f,.15f,.21f);
                Part(Ivory,s*.54f,1.67f,0,.12f,.38f,.13f,s*64);
                Part(Leaf,s*.4f,1.81f,0,.19f,.14f,.17f);
                Part(Pink,s*.42f,1.86f,.08f,.16f,.14f,.15f);
                Part(Rose,s*.82f,1.57f,.06f,.24f,.26f,.22f);
                for(int k=-2;k<=2;k++)
                    Part(Pink,s*(.82f+k*.085f),1.57f,.19f,.07f,.23f,.11f,-k*24);
                Part(Ivory,s*.87f,1.55f,.3f,.14f,.14f,.16f);
                Part(Plum,s*.19f,2.22f,.443f,.123f,.062f,.046f,s*25);
                Part(Rose,s*.19f,2.22f,.465f,.087f,.044f,.034f,s*25);
                Part(Light,s*.17f,2.24f,.497f,.019f,.02f,.015f);
                Part(Gold,s*.26f,2.82f,0,.1f,.22f,.09f,-s*19,0,0,true);
                Part(Pink,s*.24f,2.55f,.32f,.16f,.37f,.14f,s*62,0,.4f);
            }
            else
            {
                legs.Part(Plum,s*.38f,.57f,0,.29f,.43f,.29f);
                legs.Part(Ivory,s*.39f,.32f,0,.31f,.31f,.34f);
                legs.Part(Rose,s*.39f,.14f,.12f,.35f,.14f,.43f);
                Part(Leaf,s*.85f,1.26f,0,.33f,.49f,.36f,s*31);
                Part(Ivory,s*.86f,1.48f,0,.45f,.34f,.46f);
                for(int k=-1;k<=1;k++)
                    Part(k==0?Pink:Rose,s*(.87f+.21f*k),1.68f-.08f*k,.14f,.22f,.22f,.39f,-s*28);
                Part(Pink,s*.84f,1.98f,-.09f,.2f,.36f,.2f,-s*22,0,0,true);
                Part(Ivory,s*1.12f,.89f,.19f,.41f,.47f,.44f);
                Part(Rose,s*1.16f,.91f,.39f,.4f,.32f,.32f);
                for(int k=-1;k<=1;k++)
                    Part(Ivory,s*(1.15f+k*.19f),.71f,.53f,.13f,.21f,.15f,s*20);
                Part(Light,s*.17f,1.68f,.59f,.135f,.047f,.043f,s*24);
                Part(Pink,s*.22f,1.82f,.53f,.26f,.09f,.1f,s*27);
            }
        }
        float y=queen?1.72f:1.17f, depth=queen?.28f:.61f, size=queen?.25f:.39f;
        Heart(y,depth,size,Gold);
        Heart(y,depth+.04f,size*.79f,Rose);
        Heart(y,depth+.08f,size*.57f,Light);

        string name = queen ? "LoveBombQueen" : "LoveBombGuardian";
        var model = new GameObject(name);
        Bake(model,name);
        var feet = new GameObject("Legs");
        feet.transform.SetParent(model.transform,false);
        legs.Bake(feet,name+"Legs");
        model.AddComponent<LoveBombMonsterGait>().legName = "Legs";
        model.transform.localScale = Vector3.one * ((queen ? 6.225f : 4.15f) /
            model.GetComponent<MeshFilter>().sharedMesh.bounds.max.y);
        var prefab=PrefabUtility.SaveAsPrefabAsset(model,$"{Folder}/{name}.prefab");
        Object.DestroyImmediate(model);
        return prefab;
    }

    void Bake(GameObject model,string name)
    {
        string path = $"{Folder}/{name}.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh) AssetDatabase.CreateAsset(mesh = new Mesh(),path);
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.subMeshCount=faces.Length;
        for(int i=0;i<faces.Length;i++) mesh.SetTriangles(faces[i],i);
        mesh.RecalculateNormals();
        EditorUtility.SetDirty(mesh);
        model.AddComponent<MeshFilter>().sharedMesh=mesh;
        model.AddComponent<MeshRenderer>().sharedMaterials=palette;
    }
}

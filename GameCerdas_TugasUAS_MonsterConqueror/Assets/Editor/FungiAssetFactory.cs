using System.Collections.Generic;
using MonsterConqueror.PCG;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

/// <summary>Creates the reusable, lightweight Fungal Wildlands prefab set on first import.</summary>
[InitializeOnLoad]
public static class FungiAssetFactory
{
    private const string Root = "Assets/Art/Biomes/Fungi";
    private const string Prefabs = "Assets/Prefabs/Biomes/Fungi";
    private const string ConfigPath = "Assets/Resources/FungiBiomeConfig.asset";
    private static bool scheduled;

    static FungiAssetFactory()
    {
        if (!scheduled)
        {
            scheduled = true;
            EditorApplication.delayCall += EnsureAssets;
        }
    }

    [MenuItem("Monster Conqueror/Fungi/Generate Fungal Wildlands Assets")]
    public static void EnsureAssets()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (AssetDatabase.LoadAssetAtPath<FungiBiomeConfig>(ConfigPath) != null) return;

        EnsureFolder("Assets/Art");
        EnsureFolder("Assets/Art/Biomes");
        EnsureFolder(Root);
        EnsureFolder(Root + "/Models");
        EnsureFolder(Root + "/Materials");
        EnsureFolder("Assets/Prefabs/Biomes");
        EnsureFolder(Prefabs);
        EnsureFolder(Prefabs + "/Vegetation");
        EnsureFolder(Prefabs + "/Rocks");
        EnsureFolder(Prefabs + "/Buildings");
        EnsureFolder(Prefabs + "/Structures");
        EnsureFolder(Prefabs + "/Props");
        EnsureFolder(Prefabs + "/Settlements");
        EnsureFolder("Assets/Settings");
        EnsureFolder("Assets/Resources");

        Dictionary<string, Material> mats = CreateMaterials();
        Dictionary<string, GameObject> assets = new Dictionary<string, GameObject>();

        // Giant mushroom trees: four silhouettes (umbrella, column, shelf, and luminous).
        assets["Fungi_GiantMushroom_01"] = Save("Vegetation", "Fungi_GiantMushroom_01", mats, (r,m) =>
        {
            Part(r, PrimitiveType.Cylinder, "Stalk", m["Stem"], new Vector3(0,2.35f,0), new Vector3(.65f,4.7f,.65f));
            Part(r, PrimitiveType.Sphere, "UmbrellaCap", m["Purple"], new Vector3(0,4.65f,0), new Vector3(4.1f,1.45f,4.1f));
            Part(r, PrimitiveType.Cylinder, "CapUnderside", m["Lavender"], new Vector3(0,4.35f,0), new Vector3(3.6f,.32f,3.6f));
            Spots(r,m["Lavender"],4.65f,1.8f,1.6f);
        }, new Vector3(0,.65f,0), new Vector3(4.6f,5.4f,4.6f));
        assets["Fungi_GiantMushroom_02"] = Save("Vegetation", "Fungi_GiantMushroom_02", mats, (r,m) =>
        {
            Part(r, PrimitiveType.Cylinder, "Stalk", m["Stem"], new Vector3(0,3.1f,0), new Vector3(.58f,6.2f,.58f));
            Part(r, PrimitiveType.Sphere, "TallCap", m["Lavender"], new Vector3(0,6f,0), new Vector3(2.65f,1.1f,2.65f));
            Part(r, PrimitiveType.Cylinder, "Underside", m["Purple"], new Vector3(0,5.76f,0), new Vector3(2.2f,.28f,2.2f));
            Spots(r,m["TealGlow"],6.1f,1.12f,1.1f);
        }, new Vector3(0,.58f,0), new Vector3(3f,7f,3f));
        assets["Fungi_GiantMushroom_03"] = Save("Vegetation", "Fungi_GiantMushroom_03", mats, (r,m) =>
        {
            Part(r, PrimitiveType.Cylinder, "Trunk", m["Stem"], new Vector3(0,2.4f,0), new Vector3(.8f,4.8f,.8f));
            for(int i=0;i<3;i++) Part(r, PrimitiveType.Sphere,"Shelf_"+i,m[i==1?"Purple":"Lavender"],new Vector3(0,2.9f+i*.95f,.7f),new Vector3(3.8f-i*.55f,.72f,2.15f-i*.25f));
        }, new Vector3(0,.8f,0), new Vector3(4.2f,5.2f,3.3f));
        assets["Fungi_GiantMushroom_04"] = Save("Vegetation", "Fungi_GiantMushroom_04", mats, (r,m) =>
        {
            Part(r, PrimitiveType.Cylinder, "GlowingStalk", m["TealGlow"], new Vector3(0,2.8f,0), new Vector3(.8f,5.6f,.8f));
            Part(r, PrimitiveType.Sphere, "GlowCap", m["TealGlow"], new Vector3(0,5.45f,0), new Vector3(3.5f,1.55f,3.5f));
            Part(r, PrimitiveType.Sphere, "CapRim", m["Purple"], new Vector3(0,5.05f,0), new Vector3(3.15f,.42f,3.15f));
            Spots(r,m["Lavender"],5.45f,1.45f,1.45f);
        }, new Vector3(0,.8f,0), new Vector3(4f,6.2f,4f));

        assets["Fungi_MushroomCluster_01"] = Cluster("Fungi_MushroomCluster_01",mats,"Purple",3,.45f);
        assets["Fungi_MushroomCluster_02"] = Cluster("Fungi_MushroomCluster_02",mats,"Lavender",4,.75f);
        assets["Fungi_MushroomCluster_03"] = Cluster("Fungi_MushroomCluster_03",mats,"TealGlow",5,.55f);

        assets["Fungi_Rock_01"] = Rock("Fungi_Rock_01",mats,"Moss",false);
        assets["Fungi_Rock_02"] = Rock("Fungi_Rock_02",mats,"Purple",false);
        assets["Fungi_Rock_03"] = Rock("Fungi_Rock_03",mats,"Moss",true);

        assets["Fungi_Plant_01"] = Save("Vegetation","Fungi_Plant_01",mats,(r,m)=>
        {
            for(int i=0;i<5;i++) Part(r,PrimitiveType.Sphere,"FernLeaf_"+i,m["Moss"],new Vector3(Mathf.Cos(i*1.256f)*.38f,.55f,Mathf.Sin(i*1.256f)*.38f),new Vector3(.34f,1.05f,.18f),Quaternion.Euler(0, i*72, -35));
        },new Vector3(0,.2f,0),new Vector3(1.3f,1.2f,1.3f));
        assets["Fungi_Plant_02"] = Save("Vegetation","Fungi_Plant_02",mats,(r,m)=>
        {
            for(int i=0;i<3;i++){float a=i*2.094f; Part(r,PrimitiveType.Cylinder,"Stem_"+i,m["TealGlow"],new Vector3(Mathf.Cos(a)*.18f,.45f,Mathf.Sin(a)*.18f),new Vector3(.09f,.9f,.09f)); Part(r,PrimitiveType.Sphere,"Bulb_"+i,m["TealGlow"],new Vector3(Mathf.Cos(a)*.18f,.95f,Mathf.Sin(a)*.18f),Vector3.one*.34f);}
        },new Vector3(0,.1f,0),new Vector3(.9f,1.2f,.9f));
        assets["Fungi_Plant_03"] = Save("Vegetation","Fungi_Plant_03",mats,(r,m)=>
        {
            for(int i=0;i<5;i++){float a=i*1.256f; Part(r,PrimitiveType.Sphere,"Bush_"+i,m["Moss"],new Vector3(Mathf.Cos(a)*.34f,.42f+(i%2)*.12f,Mathf.Sin(a)*.34f),new Vector3(.65f,.6f,.65f));}
        },new Vector3(0,.05f,0),new Vector3(1.5f,.95f,1.5f));

        assets["Fungi_Hut_01"] = Hut("Fungi_Hut_01",mats,2.4f,2.8f,"Purple");
        assets["Fungi_Hut_02"] = Hut("Fungi_Hut_02",mats,3.2f,3.8f,"Lavender");
        assets["Fungi_ChieftainHouse_01"] = Hut("Fungi_ChieftainHouse_01",mats,5f,6f,"Purple");
        assets["Fungi_Fence_01"] = Save("Structures","Fungi_Fence_01",mats,(r,m)=>
        {
            Part(r,PrimitiveType.Cylinder,"RootRail",m["Stem"],new Vector3(0,.48f,0),new Vector3(.18f,.14f,2f),Quaternion.Euler(0,0,90));
            for(int i=0;i<4;i++) Part(r,PrimitiveType.Cylinder,"RootPost_"+i,m["Stem"],new Vector3(0,.62f,-.86f+i*.57f),new Vector3(.14f,.72f,.14f),Quaternion.Euler(0,0,(i%2==0?-12:12)));
        },new Vector3(0,.15f,0),new Vector3(.6f,1.3f,2.2f),new Vector3(.55f,1.3f,2.2f));
        assets["Fungi_Gate_01"] = Save("Structures","Fungi_Gate_01",mats,(r,m)=>
        {
            Part(r,PrimitiveType.Cylinder,"LeftRoot",m["Stem"],new Vector3(-1.05f,1.6f,0),new Vector3(.3f,3.2f,.3f));
            Part(r,PrimitiveType.Cylinder,"RightRoot",m["Stem"],new Vector3(1.05f,1.6f,0),new Vector3(.3f,3.2f,.3f));
            Part(r,PrimitiveType.Sphere,"MushroomArch",m["Purple"],new Vector3(0,3.1f,0),new Vector3(2.9f,.8f,1.05f));
            Part(r,PrimitiveType.Cylinder,"ArchUnderside",m["Lavender"],new Vector3(0,2.85f,0),new Vector3(2.45f,.22f,.85f));
        },new Vector3(0,.25f,0),new Vector3(3.2f,4f,1.4f),new Vector3(2.8f,3.8f,1.1f));
        assets["Fungi_Watchtower_01"] = Save("Structures","Fungi_Watchtower_01",mats,(r,m)=>
        {
            for(int i=0;i<4;i++){float x=i%2==0?-.65f:.65f; float z=i<2?-.65f:.65f; Part(r,PrimitiveType.Cylinder,"Support_"+i,m["Stem"],new Vector3(x,2.3f,z),new Vector3(.22f,4.6f,.22f));}
            Part(r,PrimitiveType.Cube,"Platform",m["Moss"],new Vector3(0,4.25f,0),new Vector3(2.2f,.28f,2.2f));
            Part(r,PrimitiveType.Sphere,"RoofCap",m["Lavender"],new Vector3(0,5.25f,0),new Vector3(3.4f,1.5f,3.4f));
        },new Vector3(0,.3f,0),new Vector3(3.8f,6.2f,3.8f),new Vector3(3.4f,5.8f,3.4f));
        assets["Fungi_Barrier_01"] = Save("Structures","Fungi_Barrier_01",mats,(r,m)=>
        {
            for(int i=0;i<3;i++) Part(r,PrimitiveType.Cylinder,"Root"+i,m["Stem"],new Vector3(0,.55f,-.55f+i*.55f),new Vector3(.18f,1.5f,.18f),Quaternion.Euler(0,0,i==1?0:24));
        },new Vector3(0,.1f,0),new Vector3(.8f,1.5f,2f),new Vector3(.8f,1.5f,2f));

        assets["Fungi_Lantern_01"] = Save("Props","Fungi_Lantern_01",mats,(r,m)=>
        {
            Part(r,PrimitiveType.Cylinder,"Stem",m["Stem"],new Vector3(0,.55f,0),new Vector3(.13f,1.1f,.13f));
            Part(r,PrimitiveType.Sphere,"GlowCap",m["TealGlow"],new Vector3(0,1.12f,0),new Vector3(.8f,.55f,.8f));
            Part(r,PrimitiveType.Sphere,"CapShade",m["Purple"],new Vector3(0,1.32f,0),new Vector3(1.05f,.28f,1.05f));
        },new Vector3(0,.05f,0),new Vector3(1.2f,1.65f,1.2f));
        assets["Fungi_SporePod_01"] = Save("Props","Fungi_SporePod_01",mats,(r,m)=>
        {
            Part(r,PrimitiveType.Sphere,"Pod",m["Lavender"],new Vector3(0,.45f,0),new Vector3(.85f,1f,.85f));
            Part(r,PrimitiveType.Cylinder,"Lid",m["Stem"],new Vector3(0,.95f,0),new Vector3(.48f,.16f,.48f));
        },new Vector3(0,.05f,0),new Vector3(1f,1.1f,1f));
        assets["Fungi_Crate_01"] = Save("Props","Fungi_Crate_01",mats,(r,m)=>
        {
            Part(r,PrimitiveType.Cube,"Crate",m["Stem"],new Vector3(0,.45f,0),new Vector3(.9f,.9f,.9f));
            for(int i=-1;i<=1;i++) Part(r,PrimitiveType.Cube,"Band_"+i,m["Moss"],new Vector3(i*.29f,.45f,-.46f),new Vector3(.09f,.95f,.06f));
        },new Vector3(0,.05f,0),new Vector3(1.1f,1f,1.1f),new Vector3(1f,1f,1f));
        assets["Fungi_Stump_01"] = Save("Props","Fungi_Stump_01",mats,(r,m)=>
        {
            Part(r,PrimitiveType.Cylinder,"BrokenStem",m["Stem"],new Vector3(0,.65f,0),new Vector3(.8f,1.3f,.8f),Quaternion.Euler(0,0,8));
            Part(r,PrimitiveType.Sphere,"FungalGrowth",m["TealGlow"],new Vector3(.45f,1.05f,.1f),new Vector3(.65f,.45f,.65f));
        },new Vector3(0,.1f,0),new Vector3(1.7f,1.5f,1.7f),new Vector3(1.4f,1.3f,1.4f));

        FungiBiomeConfig config = ScriptableObject.CreateInstance<FungiBiomeConfig>();
        config.name = "FungiBiomeConfig";
        config.giantMushrooms = Array("Fungi_GiantMushroom_01","Fungi_GiantMushroom_02","Fungi_GiantMushroom_03","Fungi_GiantMushroom_04");
        config.mushroomClusters = Array("Fungi_MushroomCluster_01","Fungi_MushroomCluster_02","Fungi_MushroomCluster_03");
        config.rocks = Array("Fungi_Rock_01","Fungi_Rock_02","Fungi_Rock_03");
        config.plants = Array("Fungi_Plant_01","Fungi_Plant_02","Fungi_Plant_03");
        config.villageHuts = Array("Fungi_Hut_01","Fungi_Hut_02");
        config.chieftainHouse = assets["Fungi_ChieftainHouse_01"];
        config.outpostHuts = Array("Fungi_Hut_01","Fungi_Hut_02");
        config.rootFences = Array("Fungi_Fence_01");
        config.gate = assets["Fungi_Gate_01"];
        config.watchtower = assets["Fungi_Watchtower_01"];
        config.lanterns = Array("Fungi_Lantern_01");
        config.props = Array("Fungi_SporePod_01","Fungi_Crate_01","Fungi_Stump_01");
        AssetDatabase.CreateAsset(config, ConfigPath);
        AssetDatabase.SaveAssets();
        Debug.Log("[FungiAssetFactory] Created reusable Fungal Wildlands prefabs and config.");

        GameObject[] Array(params string[] names)
        {
            List<GameObject> list = new List<GameObject>();
            foreach (string assetName in names) if (assets.TryGetValue(assetName, out GameObject asset)) list.Add(asset);
            return list.ToArray();
        }
    }

    private delegate void BuildParts(GameObject root, Dictionary<string, Material> mats);

    private static GameObject Cluster(string name, Dictionary<string, Material> mats, string cap, int count, float height)
    {
        return Save("Vegetation",name,mats,(r,m)=>{
            for(int i=0;i<count;i++){float a=i*6.28318f/count; float rad=.25f+(i%2)*.22f; float h=height*(.7f+(i%3)*.16f); Vector3 p=new Vector3(Mathf.Cos(a)*rad,h*.38f,Mathf.Sin(a)*rad); Part(r,PrimitiveType.Cylinder,"Stem_"+i,m["Stem"],p,new Vector3(.1f,h*.76f,.1f)); Part(r,PrimitiveType.Sphere,"Cap_"+i,m[cap],p+Vector3.up*h*.42f,new Vector3(.42f,h*.32f,.42f));}
        },new Vector3(0,.05f,0),new Vector3(1.25f,height,1.25f));
    }

    private static GameObject Rock(string name, Dictionary<string, Material> mats, string baseMat, bool glow)
    {
        return Save("Rocks",name,mats,(r,m)=>{
            Part(r,PrimitiveType.Sphere,"MainRock",m[baseMat],new Vector3(0,.48f,0),new Vector3(1.45f,1f,1.25f));
            Part(r,PrimitiveType.Sphere,"SideRock",m["Stem"],new Vector3(.58f,.28f,.25f),new Vector3(.85f,.62f,.72f));
            if(glow) for(int i=0;i<3;i++) Part(r,PrimitiveType.Sphere,"GlowGrowth_"+i,m["TealGlow"],new Vector3(-.25f+i*.25f,.9f,.48f),Vector3.one*.25f);
        },new Vector3(0,.08f,0),new Vector3(1.8f,1.5f,1.7f),new Vector3(1.6f,1.4f,1.5f));
    }

    private static GameObject Hut(string name, Dictionary<string, Material> mats, float width, float height, string cap)
    {
        return Save(name.Contains("Chieftain")?"Settlements":"Buildings",name,mats,(r,m)=>{
            float stemH=height*.62f;
            Part(r,PrimitiveType.Cylinder,"OrganicWalls",m["Stem"],new Vector3(0,stemH*.5f,0),new Vector3(width*.55f,stemH,width*.55f));
            Part(r,PrimitiveType.Sphere,"MushroomRoof",m[cap],new Vector3(0,stemH,0),new Vector3(width*1.4f,height*.48f,width*1.4f));
            Part(r,PrimitiveType.Cylinder,"RoofRim",m["Lavender"],new Vector3(0,stemH-.15f,0),new Vector3(width*1.2f,.2f,width*1.2f));
            Part(r,PrimitiveType.Cube,"Door",m["Purple"],new Vector3(0,.68f,width*.51f),new Vector3(.65f,1.35f,.12f));
            Part(r,PrimitiveType.Sphere,"WindowLeft",m["TealGlow"],new Vector3(-width*.3f,stemH*.64f,width*.45f),Vector3.one*.24f);
            Part(r,PrimitiveType.Sphere,"WindowRight",m["TealGlow"],new Vector3(width*.3f,stemH*.64f,width*.45f),Vector3.one*.24f);
        },new Vector3(0,.1f,0),new Vector3(width*1.5f,height,width*1.5f),new Vector3(width*1.2f,height*.85f,width*1.2f));
    }

    private static void Spots(GameObject root, Material material, float y, float x, float size)
    {
        for(int i=0;i<5;i++){float a=i*1.256f; Part(root,PrimitiveType.Sphere,"CapSpot_"+i,material,new Vector3(Mathf.Cos(a)*x,y+.18f,Mathf.Sin(a)*x),Vector3.one*size);}
    }

    private static GameObject Save(string category, string name, Dictionary<string, Material> mats, BuildParts build,
        Vector3 colliderCenter, Vector3 colliderSize, Vector3? boxCollider = null)
    {
        string path = Prefabs + "/" + category + "/" + name + ".prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        GameObject root = new GameObject(name);
        build(root,mats);
        NavMeshModifier nav = root.AddComponent<NavMeshModifier>();
        nav.ignoreFromBuild = true;
        nav.applyToChildren = true;
        if(boxCollider.HasValue)
        {
            BoxCollider collider=root.AddComponent<BoxCollider>(); collider.center=colliderCenter; collider.size=boxCollider.Value;
        }
        else if(category=="Vegetation" && name.StartsWith("Fungi_Giant"))
        {
            CapsuleCollider collider=root.AddComponent<CapsuleCollider>(); collider.center=colliderCenter; collider.height=colliderSize.y; collider.radius=.42f;
        }
        else if(category=="Buildings" || category=="Settlements")
        {
            BoxCollider collider=root.AddComponent<BoxCollider>(); collider.center=colliderCenter; collider.size=colliderSize;
        }
        GameObject prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void Part(GameObject root, PrimitiveType primitive, string name, Material material,
        Vector3 position, Vector3 scale, Quaternion? rotation = null)
    {
        GameObject part=GameObject.CreatePrimitive(primitive);
        part.name=name;
        part.transform.SetParent(root.transform,false);
        part.transform.localPosition=position;
        part.transform.localScale=scale;
        if(rotation.HasValue) part.transform.localRotation=rotation.Value;
        Renderer renderer=part.GetComponent<Renderer>();
        renderer.sharedMaterial=material;
        Collider collider=part.GetComponent<Collider>();
        if(collider!=null) Object.DestroyImmediate(collider);
    }

    private static Dictionary<string, Material> CreateMaterials()
    {
        Dictionary<string, Material> result=new Dictionary<string, Material>();
        result["Stem"]=CreateMaterial("Mat_Fungi_OrganicBeige",new Color32(151,120,102,255),false);
        result["Purple"]=CreateMaterial("Mat_Fungi_MushroomPurple",new Color32(89,68,119,255),false);
        result["Lavender"]=CreateMaterial("Mat_Fungi_Lavender",new Color32(151,105,179,255),false);
        result["TealGlow"]=CreateMaterial("Mat_Fungi_BioluminescentTeal",new Color32(71,185,175,255),true);
        result["Moss"]=CreateMaterial("Mat_Fungi_Moss",new Color32(105,137,85,255),false);
        return result;
    }

    private static Material CreateMaterial(string name, Color color, bool emission)
    {
        string path=Root+"/Materials/"+name+".mat";
        Material existing=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(existing!=null) return existing;
        Shader shader=Shader.Find("Universal Render Pipeline/Lit");
        if(shader==null) shader=Shader.Find("Standard");
        Material material=new Material(shader){name=name,color=color,enableInstancing=true};
        if(material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",color);
        if(emission && material.HasProperty("_EmissionColor")){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*1.35f);}
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        if(AssetDatabase.IsValidFolder(path)) return;
        string parent=System.IO.Path.GetDirectoryName(path).Replace('\\','/');
        string folder=System.IO.Path.GetFileName(path);
        if(!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent,folder);
    }
}

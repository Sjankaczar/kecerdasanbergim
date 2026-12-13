using System.Collections.Generic;
using MonsterConqueror.AI;
using MonsterConqueror.PCG;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed class LoveBombCourtFactory
{
    const string Folder="Assets/Prefabs/Love Bomb Area/Court";
    const int Cream=0, Rose=1, Blush=2, Gold=3, Wine=4, Glow=5, Aqua=6, Leaf=7, Mauve=8;
    readonly List<Vector3> points=new();
    readonly List<int>[] faces=new List<int>[9];
    readonly Material[] palette=new Material[9];
    GameObject model;
    Mesh heart,petal;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector3 Up(float y)=>Vector3.up*y;
    static Vector3 Rad(float a,float r)=>P(Sin(a)*r,0,Cos(a)*r);

    [MenuItem("Monster Conqueror/Love Bomb/Test Court In Play Mode")]
    public static void TestCourt()
    {
        if (!Application.isPlaying) return;
        var arena=Object.FindAnyObjectByType<LoveBombCourt>();
        if (!arena) throw new System.InvalidOperationException("Missing Love Bomb arena");
        var door=arena.transform.parent.GetComponentInChildren<LoveBombPalaceDoor>();
        var palace=door.transform;
        Vector3 toward=Vector3.ProjectOnPlane(arena.transform.position-palace.position,Vector3.up);
        Debug.Assert(Vector3.Dot(palace.forward,toward.normalized)>.999f);
        int entrances=0;
        foreach(Transform obj in arena.transform.parent)
        {
            if(!obj.name.StartsWith("HeartGate")) continue;
            entrances++;
            Vector3 outside=Vector3.ProjectOnPlane(obj.position-arena.transform.position,Vector3.up);
            Debug.Assert(Vector3.Dot(obj.forward,outside.normalized)>.999f);
        }
        Debug.Assert(entrances>0);
        var left=door.left.localRotation;
        var right=door.right.localRotation;
        try
        {
            door.left.localRotation=Quaternion.Euler(0,94,0);
            door.right.localRotation=Quaternion.Euler(0,-94,0);
            Physics.SyncTransforms();
            var start=palace.TransformPoint(0,1,3);
            foreach(var hit in Physics.SphereCastAll(start,.4f,-palace.forward,3*palace.lossyScale.z))
                if(hit.transform.IsChildOf(palace))
                    throw new System.InvalidOperationException("Palace doorway blocked by "+hit.transform.name);
            Debug.Log($"Entrance check: {entrances} gates facing roads, palace facing arena, doorway clear");
        }
        finally
        {
            door.left.localRotation=left;
            door.right.localRotation=right;
            Physics.SyncTransforms();
        }
        var config=AssetDatabase.LoadAssetAtPath<LoveBombBiomeConfig>("Assets/Resources/LoveBombBiomeConfig.asset");
        var queen=config.queen.GetComponent<LoveBombMonsterGait>();
        var guardian=config.guardian.GetComponent<LoveBombMonsterGait>();
        foreach(var fx in new[]{queen.primaryEffect,queen.secondaryEffect,guardian.primaryEffect})
            Object.Instantiate(fx,arena.transform.position,Quaternion.identity,arena.transform);
        Debug.Log("Court test: "+arena.transform.parent.childCount+" instances, three effects triggered");
    }

    public static void Generate(LoveBombBiomeConfig config)
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Prefabs/Love Bomb Area","Court");
        var kit=new LoveBombCourtFactory();
        kit.Create(config);
    }

    void Create(LoveBombBiomeConfig c)
    {
        string[] hex={"FFE1CD","DA205F","FF799C","FFB646","552342","FFF1A9","69E6DF","82A62F","C57988"};
        for(int i=0;i<hex.Length;i++)
        {
            faces[i]=new();
            string path=(i==Aqua || i==Mauve ? Folder : "Assets/Prefabs/Love Bomb Area/Elites")+"/"+hex[i]+".mat";
            palette[i]=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!palette[i])
            {
                ColorUtility.TryParseHtmlString("#"+hex[i],out var color);
                palette[i]=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=color};
                AssetDatabase.CreateAsset(palette[i],path);
            }
        }
        Palace(); c.palace=Save("QueensPalace");
        Arena(); model.AddComponent<LoveBombCourt>(); c.arena=Save("RoseArena",true);
        Gate(); c.heartGate=Save("HeartGate");
        Fountain(); c.fountain=Save("HeartFountain");
        Furniture(c);
        Decorations(c);
        Heart(Rose,Vector3.zero,.95f);
        heart=Bake("HeartParticle");
        Band(Blush,Vector3.zero,-.45f,0,.05f,.28f,6,.32f);
        Band(Blush,Vector3.zero,.05f,.28f,.38f,0,6,.32f);
        petal=Bake("RosePetal");
        c.petals=Effect(LoveBombEffect.Style.Petals);
        var burst=Effect(LoveBombEffect.Style.LoveBurst);
        var wave=Effect(LoveBombEffect.Style.CharmWave);
        var slam=Effect(LoveBombEffect.Style.GroundSlam);
        Bind(c.queen,burst,wave);
        Bind(c.guardian,slam,null);
    }

    static void Bind(GameObject prefab,GameObject first,GameObject second)
    {
        using var scope=new PrefabUtility.EditPrefabContentsScope(AssetDatabase.GetAssetPath(prefab));
        var gait=scope.prefabContentsRoot.GetComponent<LoveBombMonsterGait>();
        gait.primaryEffect=first;
        gait.secondaryEffect=second;
    }

    void Tri(int mat,Vector3 a,Vector3 b,Vector3 c)
    {
        int n=points.Count;
        points.Add(a);points.Add(b);points.Add(c);
        faces[mat].Add(n);faces[mat].Add(n+1);faces[mat].Add(n+2);
    }
    void Quad(int m,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        Tri(m,a,b,c); Tri(m,a,c,d);
    }
    void Band(int m,Vector3 p,float low,float r,float high,float top,int n=16,float depth=1)
    {
        Vector3 At(int i,float y,float radius)
        {
            var v=Rad(i*2*PI/n,radius);
            v.z*=depth;
            return p+v+Up(y);
        }
        for(int i=0;i<n;i++)
        {
            var a=At(i,low,r);var b=At(i+1,low,r);
            var c=At(i+1,high,top);var d=At(i,high,top);
            if(r>0){Tri(m,a,b,d);Tri(m,p+Up(low),b,a);}
            if(top>0){Tri(m,b,c,d);Tri(m,p+Up(high),d,c);}
        }
    }
    void Ring(int m,float y,float r,float width,int n=64)
    {
        for(int i=0;i<n;i++)
        {
            float a=i*2*PI/n,b=(i+1)*2*PI/n;
            Quad(m,Up(y)+Rad(a,r),Up(y)+Rad(b,r),Up(y)+Rad(b,r-width),Up(y)+Rad(a,r-width));
        }
    }
    void Beam(int m,Vector3 a,Vector3 b,float w,float d)
    {
        Vector3 forward=(b-a).normalized;
        Vector3 x=Vector3.Cross(forward,Abs(forward.z)>.95f?Vector3.up:Vector3.forward).normalized*w*.5f;
        Vector3 z=Vector3.Cross(forward,x)*d*.5f;
        Vector3[] v={x+z,-x+z,-x-z,x-z};
        for(int i=0;i<4;i++)
        {
            var u=v[i];var t=v[(i+1)%4];
            Quad(m,a+u,a+t,b+t,b+u);
            Tri(m,b,b+u,b+t);Tri(m,a,a+t,a+u);
        }
    }
    void Box(int m,Vector3 p,float w,float h,float d)=>Beam(m,p-Up(h/2),p+Up(h/2),w,d);
    static Vector3 HeartPoint(float a)
    {
        return P(Sin(a)*Sin(a)*Sin(a),(13*Cos(a)-5*Cos(2*a)-2*Cos(3*a)-Cos(4*a)+2)/16,0);
    }
    void Heart(int m,Vector3 p,float size,float yaw=0)
    {
        Quaternion q=Quaternion.Euler(0,yaw,0);
        Vector3 tip=q*Vector3.forward*size*.36f;
        for(int i=0;i<32;i++)
        {
            Vector3 a=p+q*HeartPoint(i*PI/16)*size,b=p+q*HeartPoint((i+1)*PI/16)*size;
            Tri(m,p+tip,b,a);Tri(m,p-tip,a,b);
        }
    }
    void Jewel(Vector3 p,float size)
    {
        Heart(Gold,p,size);
        Heart(Rose,p+Vector3.forward*size*.15f,size*.8f);
        Heart(Glow,p+Vector3.forward*size*.35f,size*.42f);
    }
    void Bloom(Vector3 p,float size)
    {
        for(int j=0;j<6;j++)
        {
            var v=Rad(j*PI/3,size*.56f);
            Band(j%2==0?Rose:Blush,p+v,0,size*.5f,size*.63f,size*.32f,7);
        }
        Band(Glow,p,0,size*.36f,size*.74f,size*.27f,7);
    }
    void Spire(Vector3 p,float radius,float h,float rise,bool upper=false)
    {
        Band(Cream,p,upper ? 3.5f : -.35f,radius*1.06f,h,radius);
        if (!upper) Band(Mauve,p,0,radius*1.15f,.4f,radius*1.08f);
        Band(Gold,p,h-.3f,radius,h,radius*1.18f);
        for(int i=0;i<8;i++)
        {
            Vector3 window=p+Rad(i*PI/4,radius*.98f);
            Band(Wine,window,h-1.9f,radius*.17f,h-.82f,radius*.17f,8);
            Band(Glow,window,h-1.75f,radius*.18f,h-.95f,radius*.18f,8);
            Band(Gold,window,h-.85f,radius*.22f,h-.58f,0,8);
        }
        for(int j=0;j<6;j++)
        {
            float t=j/6f;
            Band(j%2==0?Rose:Blush,p,h+t*rise,radius*(1.32f-t*1.24f),h+(j+1)*rise/6,radius*(1.02f-t*1.2f));
        }
        Band(Gold,p,h+rise-.12f,.16f,h+rise+.62f,0,8);
        Heart(Rose,p+Up(h+rise+.55f),.29f);
    }
    void Palace()
    {
        model=new GameObject();
        Spire(P(0,0,-.3f),1.69f,6.8f,3.95f,true);
        // A walkable vestibule below the central tower.
        Box(Cream,P(0,1.6f,-1.72f),4,3.95f,.28f);
        Solid(P(0,1.6f,-1.72f),P(4,3.95f,.28f));
        Box(Cream,P(0,3.45f,0),4,.52f,3.22f);
        Box(Wine,P(0,1.55f,-1.55f),2.6f,3.2f,.06f);
        Jewel(P(0,1.68f,-1.44f),.84f);
        Box(Gold,P(0,3.73f,.55f),4.08f,.17f,2.22f);
        for(int s=-1;s<=1;s+=2)
        {
            Spire(P(s*1.85f,0,.62f),.72f,4.6f,2.35f);
            Beam(Rose,P(0,5.57f,1.55f),P(s*1.87f,3.72f,1.55f),.38f,1.08f);
            Tri(Blush,P(0,3.7f,1.68f),P(s*1.9f,3.7f,1.68f),P(0,5.6f,1.68f));
            Tri(Blush,P(0,5.6f,1.68f),P(s*1.9f,3.7f,1.68f),P(0,3.7f,1.68f));
            Box(Cream,P(s*1.65f,1.6f,0),.72f,3.95f,3.2f);
            Solid(P(s*1.88f,1.6f,0),P(1.26f,3.95f,3.2f));
            Box(Gold,P(s*1.26f,1.58f,1.7f),.17f,3.2f,.24f);
            Box(Wine,P(s*1.4f,1.58f,1.68f),.12f,3.2f,.18f);
            for(int i=0;i<6;i++) Bloom(P(s*1.52f,i*.5f+.24f,1.78f),.17f);
        }
        Jewel(P(0,4.32f,1.9f),.63f);
        Box(Gold,P(0,3.21f,1.72f),2.78f,.2f,.28f);
        Jewel(P(0,3.49f,1.93f),.4f);
        model.AddComponent<LoveBombPalaceDoor>();
    }

    void AddDoors(LoveBombPalaceDoor door)
    {
        for(int s=-1;s<=1;s+=2)
        {
            var panel = new GameObject(s<0 ? "LeftDoor" : "RightDoor");
            panel.transform.SetParent(door.transform,false);
            panel.transform.localPosition=P(s*1.18f,0,1.61f);
            if(s<0) door.left=panel.transform;
            else door.right=panel.transform;
            float x=-s*.59f;
            Box(Wine,P(x,1.56f,0),1.18f,3.08f,.14f);
            for(int j=0;j<2;j++)
            {
                float y=j==0 ? .71f : 2.21f;
                float h=j==0 ? 1.08f : 1.46f;
                Box(Gold,P(x,y,.076f),.96f,h,.055f);
                Box(Rose,P(x,y,.11f),.84f,h-.13f,.04f);
            }
            Heart(Blush,P(x,2.24f,.14f),.32f);
            Heart(Gold,P(-s*.97f,1.37f,.18f),.15f);
            Box(Gold,P(-s*1.14f,1.56f,.078f),.055f,3.07f,.04f);
            var colors=new List<Material>();
            for(int i=0;i<faces.Length;i++) if(faces[i].Count>0) colors.Add(palette[i]);
            panel.AddComponent<MeshFilter>().sharedMesh=Bake("Palace"+panel.name);
            panel.AddComponent<MeshRenderer>().sharedMaterials=colors.ToArray();
            panel.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
            var box=panel.AddComponent<BoxCollider>();
            box.center=P(x,1.56f,0);
            box.size=P(1.18f,3.08f,.16f);
        }
    }
    void Arena()
    {
        model=new GameObject();
        Band(Mauve,Vector3.zero,-.22f,5.45f,.026f,5.45f,64);
        Band(Cream,Vector3.zero,.027f,4.92f,.033f,4.92f,64);
        Ring(Gold,.04f,5.39f,.1f);Ring(Gold,.043f,4.93f,.1f);Ring(Rose,.044f,4.68f,.07f);
        for(int i=0;i<16;i++)
        {
            float a=i*PI/8;
            Vector3 dir=Rad(a,1),side=Rad(a+PI/2,1);
            Vector3 v=Up(.047f);
            Quad(i%2==0?Blush:Mauve,v+dir*1.35f,v+dir*3-side*.49f,v+dir*4.53f,v+dir*3+side*.49f);
            Band(Glow,dir*5.12f,.042f,.145f,.055f,.145f,4);
        }
        Ring(Gold,.051f,1.54f,.11f);
        for(int i=0;i<32;i++)
        {
            Vector3 Flat(float a){var v=HeartPoint(a);return P(v.x,.058f,v.y)*1.22f;}
            Tri(Rose,Up(.071f),Flat(i*PI/16),Flat((i+1)*PI/16));
        }
    }
    void Gate()
    {
        model=new GameObject();
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 p=P(s*2.35f,0,0);
            Band(Mauve,p,-.36f,.49f,.55f,.43f);
            Band(Cream,p,.55f,.36f,3.45f,.33f);
            Band(Gold,p,3.43f,.5f,3.67f,.48f);
            Band(Rose,p,3.67f,.56f,4.65f,0);
            Heart(Glow,p+Up(4.61f),.26f);
            Solid(p+Up(1.9f),P(.84f,3.8f,.84f));
            Vector3 Arc(float t)=>P(s*2.4f*Sin(t),3.3f+1.7f*Cos(t)+.72f*Sin(t*2),0);
            for(int i=0;i<14;i++)
            {
                var a=Arc(i*PI/28);var b=Arc((i+1)*PI/28);
                Beam(Leaf,a,b,.34f,.42f);
                Bloom(a+P(0,.04f,.2f),.25f);
                Beam(Gold,a-Up(.21f),b-Up(.21f),.09f,.4f);
            }
            for(int j=0;j<8;j++) Bloom(p+Rad(j*.81f,.38f)+Up(.52f+j*.36f),.21f);
        }
        Jewel(Up(4.92f),.76f);
    }
    void Fountain()
    {
        model=new GameObject();
        Band(Mauve,Vector3.zero,-.18f,1.35f,.3f,1.35f,24);
        Band(Cream,Vector3.zero,.3f,1.29f,.56f,1.42f,24);
        Band(Aqua,Vector3.zero,.56f,1.25f,.59f,1.25f,24);
        Ring(Gold,.568f,1.36f,.08f,24);
        Band(Cream,Vector3.zero,.58f,.36f,1.47f,.18f);
        Band(Gold,Vector3.zero,1.4f,.25f,1.7f,.75f);
        Band(Aqua,Vector3.zero,1.7f,.7f,1.76f,.7f);
        for(int i=0;i<10;i++)
        {
            Vector3 d=Rad(i*PI/5,1);
            Beam(Aqua,d*.68f+Up(1.73f),d*.91f+Up(1.53f),.07f,.07f);
            Beam(Aqua,d*.91f+Up(1.53f),d*1.08f+Up(.58f),.07f,.07f);
            Bloom(d*1.32f+Up(.57f),.14f);
        }
        Jewel(Up(2.32f),.61f);
        Solid(Up(.48f),P(2.32f,1,2.32f));
    }
    void Furniture(LoveBombBiomeConfig c)
    {
        model=new GameObject();
        for(int i=-1;i<=1;i++) Box(i==0?Blush:Mauve,P(0,.54f,i*.2f),1.8f,.11f,.17f);
        for(int i=0;i<2;i++) Box(Blush,P(0,.83f+.22f*i,-.26f),1.8f,.18f,.1f);
        for(int s=-1;s<=1;s+=2)
        {
            Box(Wine,P(.7f*s,.52f,-.25f),.12f,1.21f,.12f);
            Box(Wine,P(.7f*s,.2f,.21f),.12f,.68f,.12f);
            Box(Gold,P(.7f*s,.78f,0),.13f,.09f,.68f);
        }
        Heart(Rose,P(0,1.04f,-.17f),.23f);
        Solid(Up(.46f),P(1.8f,.92f,.65f));
        c.bench=Save("RoseBench");
        model=new GameObject();
        Band(Mauve,Vector3.zero,-.24f,.26f,.28f,.19f);
        Band(Wine,Vector3.zero,.28f,.092f,1.84f,.065f,8);
        Band(Gold,Vector3.zero,1.77f,.13f,1.92f,.29f,8);
        Band(Glow,Vector3.zero,1.92f,.21f,2.48f,.25f,8);
        Band(Rose,Vector3.zero,2.48f,.37f,2.81f,.04f,8);
        Heart(Gold,Up(2.84f),.16f);
        for(int i=0;i<4;i++) Band(Gold,Rad(i*PI/2,.24f),1.92f,.025f,2.48f,.025f,6);
        c.lantern=Save("HeartLantern");
    }
    void Decorations(LoveBombBiomeConfig c)
    {
        model=new GameObject();
        Band(Cream,Vector3.zero,-.26f,.78f,.28f,.68f,8);
        Band(Gold,Vector3.zero,.28f,.68f,.39f,.72f,8);
        for(int i=0;i<6;i++)
        {
            Vector3 p=Rad(i*PI/3,.51f);
            Band(Blush,p,.39f,.12f,1.07f,.31f,5);
            Band(Rose,p,1.07f,.31f,1.55f,0,5);
            Bloom(p+Up(.42f),.27f);
        }
        Band(Rose,Vector3.zero,.36f,.26f,2.48f,.62f,6);
        Band(Blush,Vector3.zero,2.48f,.62f,3.81f,0,6);
        Jewel(P(0,2.26f,.54f),.39f);
        Solid(Up(1.25f),P(1.1f,2.5f,1.1f));
        c.crystal=Save("HeartCrystal");
        model=new GameObject();
        for(int i=-1;i<=1;i++)
        {
            Box(i==0?Blush:Mauve,P(i*.67f,-.071f,0),.65f,.21f,.88f);
            Box(i==0?Cream:Blush,P(i*.67f,.034f,0),.58f,.029f,.81f);
        }
        c.paving=Save("PinkCobblestones",true);
    }
    GameObject Effect(LoveBombEffect.Style style)
    {
        model=new GameObject();
        bool ambient=style==LoveBombEffect.Style.Petals;
        if(!ambient)
        {
            Ring(Glow,.19f,2.6f,.12f);
            Ring(Rose,.16f,2.47f,.21f);
            if(style==LoveBombEffect.Style.CharmWave)
                for(int i=1;i<=3;i++) Ring(Blush,.2f+i*.34f,2.6f-i*.32f,.08f);
            for(int i=0;i<12;i++)
            {
                float a=i*PI/6;
                Vector3 pos=Rad(a,2.28f);
                if(style==LoveBombEffect.Style.GroundSlam)
                    Band(i%2==0?Rose:Blush,pos,0,.37f,i%2==0?1.5f:.86f,0,5);
                else Heart(i%2==0?Glow:Rose,pos+Up(.68f),.34f,a*Rad2Deg);
            }
        }
        var fx=model.AddComponent<LoveBombEffect>();
        fx.style=style;
        fx.particle=ambient?petal:heart;
        fx.surface=palette[ambient?Blush:Rose];
        return Save(style.ToString(),true);
    }
    void Solid(Vector3 center,Vector3 size)
    {
        var box=model.AddComponent<BoxCollider>();
        box.center=center;
        box.size=size;
    }
    Mesh Bake(string name)
    {
        string path=$"{Folder}/{name}.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh) AssetDatabase.CreateAsset(mesh=new Mesh(),path);
        mesh.Clear();
        mesh.SetVertices(points);
        int count=0;
        foreach(var list in faces) if(list.Count>0) count++;
        mesh.subMeshCount=count;
        int index=0;
        foreach(var list in faces)
        {
            if(list.Count>0) mesh.SetTriangles(list,index++);
            list.Clear();
        }
        points.Clear();
        mesh.RecalculateNormals();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }
    GameObject Save(string name,bool decorative=false)
    {
        model.name=name;
        if(points.Count>0)
        {
            var colors=new List<Material>();
            for(int i=0;i<faces.Length;i++) if(faces[i].Count>0) colors.Add(palette[i]);
            model.AddComponent<MeshFilter>().sharedMesh=Bake(name);
            model.AddComponent<MeshRenderer>().sharedMaterials=colors.ToArray();
        }
        if(model.TryGetComponent(out LoveBombPalaceDoor door)) AddDoors(door);
        if(decorative) model.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
        var prefab=PrefabUtility.SaveAsPrefabAsset(model,$"{Folder}/{name}.prefab");
        Object.DestroyImmediate(model);
        return prefab;
    }
}

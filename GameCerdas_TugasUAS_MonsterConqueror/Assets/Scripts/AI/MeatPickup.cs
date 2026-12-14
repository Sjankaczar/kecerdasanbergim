using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterConqueror.AI
{
    [DisallowMultipleComponent]
    public sealed class MeatPickup : MonoBehaviour, IPlayerInteractable
    {
        private static Mesh roast, sphere;
        private static Material caramel, bone, sear, glaze;
        private static Sprite halo, star;
        private Transform food, glow;
        private readonly Transform[] sparkles = new Transform[5];
        private float phase;
        private bool taken;
        public string InteractionPrompt => taken ? null : "[E] Ambil Meat   •   [H] Makan";

        public static MeatPickup Spawn(Transform parent, Vector3 floor, bool expires = true)
        {
            var root = new GameObject("Meat • Roasted drumstick");
            root.transform.position = floor + Vector3.up * .72f;
            root.transform.SetParent(parent, true);
            var trigger = root.AddComponent<SphereCollider>();
            trigger.radius = .24f;
            trigger.isTrigger = true;
            var drop = root.AddComponent<MeatPickup>();
            if (expires) Destroy(root, 90f);
            return drop;
        }

        public void Interact(GameObject player)
        {
            if (taken || !player || !player.TryGetComponent<PlayerInteractionController>(out var bag)
                || !bag.CollectMeat()) return;
            taken = true;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Awake()
        {
            if (!roast) BuildAssets();
            phase = transform.position.x * 1.37f + transform.position.z;
            food = new GameObject("Drumstick").transform;
            food.SetParent(transform, false);
            Part("Roast", caramel, Vector3.zero, Vector3.one, roast);
            Part("Bone", bone, new Vector3(0,-.21f,0), new Vector3(.083f,.35f,.083f));
            for (int side=-1; side<=1; side+=2)
            {
                Part("Knuckle", bone, new Vector3(side*.043f,-.354f,0),new Vector3(.113f,.115f,.12f));
                for (int i=-1; i<=1; i++)
                {
                    float y = .146f+i*.063f;
                    float z = side*(i==0 ? .16f : .147f);
                    Part("Grill mark",sear,new Vector3(.018f,y,z),new Vector3(.19f,.018f,.04f))
                        .localRotation = Quaternion.Euler(0,0,-19f);
                }
                Part("Glaze",glaze,new Vector3(-.063f,.226f,side*.123f),new Vector3(.045f,.092f,.029f))
                    .localRotation = Quaternion.Euler(0,0,24);
            }
            glow = SpritePart("Honey glow",halo,new Color(1f,.65f,.12f,.84f));
            for (int i=0; i<sparkles.Length; i++)
                sparkles[i] = SpritePart("Glimmer",star,new Color(1f,.92f,.49f,1));
        }

        private Transform Part(string label, Material mat, Vector3 point, Vector3 size, Mesh mesh = null)
        {
            var part = new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            part.transform.SetParent(food,false);
            part.transform.localPosition = point;
            part.transform.localScale = mesh ? size : size/sphere.bounds.size.x;
            part.GetComponent<MeshFilter>().sharedMesh = mesh ? mesh : sphere;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return part.transform;
        }

        private Transform SpritePart(string label, Sprite sprite, Color tint)
        {
            var item = new GameObject(label,typeof(SpriteRenderer));
            item.transform.SetParent(transform,false);
            var renderer = item.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = tint;
            return item.transform;
        }

        private void LateUpdate()
        {
            float t = Time.time;
            float bob = Mathf.Sin(t*3.2f+phase);
            food.localPosition = Vector3.up * (.08f*bob);
            food.localRotation = Quaternion.Euler(0,t*72f+phase*35f,-38f+4f*bob);
            Camera view = Camera.main;
            if (!view) return;
            glow.rotation = view.transform.rotation;
            glow.position = food.position + view.transform.forward*.18f;
            glow.localScale = Vector3.one * (1.52f+.13f*bob);
            for (int i=0; i<sparkles.Length; i++)
            {
                float a = i*2.4f+phase;
                float u = Mathf.Repeat(t*.72f+i*.2f+phase,1);
                var s = sparkles[i];
                s.localPosition = new Vector3(Mathf.Cos(a+t)*.37f,u*.93f-.42f,Mathf.Sin(a+t)*.37f);
                s.rotation = view.transform.rotation;
                s.localScale = Vector3.one * (.145f*Mathf.Sin(u*Mathf.PI));
            }
        }

        private static Material Finish(Color color, float shine)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) {color=color, enableInstancing=true};
            mat.SetFloat("_Smoothness",shine);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",color.linear*.28f);
            return mat;
        }

        private static void BuildAssets()
        {
            sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            caramel = Finish(new Color(.96f,.43f,.095f),.48f);
            sear = Finish(new Color(.49f,.137f,.035f),.25f);
            glaze = Finish(new Color(1,.81f,.39f),.74f);
            bone = Finish(new Color(1,.925f,.75f),.27f);
            halo = LightSprite(false);
            star = LightSprite(true);

            // Asymmetric profile, narrow at the exposed bone and plump at the top.
            float[] y = {-.151f,-.135f,-.087f,.005f,.096f,.17f,.24f,.294f,.326f,.339f};
            float[] r = {0,.066f,.09f,.139f,.18f,.19f,.168f,.125f,.069f,0};
            const int sides = 20;
            var points = new Vector3[y.Length*sides];
            var indices = new int[(y.Length-1)*sides*6];
            int n = 0;
            for (int j=0; j<y.Length; j++)
                for (int i=0; i<sides; i++)
                {
                    int v = j*sides+i;
                    float angle = i*Mathf.PI*2/sides;
                    float radius = r[j]*(1+.035f*Mathf.Cos(angle*3+j*.32f));
                    points[v] = new Vector3(Mathf.Cos(angle)*radius+.055f*(y[j]+.14f),y[j],
                        Mathf.Sin(angle)*radius*.88f);
                    if (j==0) continue;
                    int next = j*sides+(i+1)%sides;
                    indices[n++]=v-sides; indices[n++]=v; indices[n++]=next;
                    indices[n++]=v-sides; indices[n++]=next; indices[n++]=next-sides;
                }
            roast = new Mesh { name="Honey roast", vertices=points, triangles=indices };
            roast.RecalculateNormals();
        }

        private static Sprite LightSprite(bool sparkle)
        {
            const int size = 64;
            var tex = new Texture2D(size,size,TextureFormat.RGBA32,false) {wrapMode=TextureWrapMode.Clamp};
            for (int y=0;y<size;y++)
                for (int x=0;x<size;x++)
                {
                    float u = Mathf.Abs((x+.5f)/32f-1);
                    float v = Mathf.Abs((y+.5f)/32f-1);
                    float radius = Mathf.Sqrt(u*u+v*v);
                    float alpha = sparkle ? Mathf.Clamp01(2.7f*(1-u-v-10*u*v)) :
                        Mathf.Pow(Mathf.Clamp01(1-radius),1.75f);
                    tex.SetPixel(x,y,new Color(1,1,1,alpha));
                }
            tex.Apply(false,true);
            return Sprite.Create(tex,new Rect(0,0,size,size),Vector2.one*.5f,size,0,SpriteMeshType.FullRect);
        }
    }
}

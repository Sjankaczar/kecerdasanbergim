using UnityEngine;

namespace MonsterConqueror.AI
{
    /// <summary>Shows the imported player model while keeping its size aligned with the capsule controller.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerModelVisual : MonoBehaviour
    {
        [SerializeField] private string resourcePath = "PlayerVisual/assasin";
        [SerializeField, Min(0.1f)] private float targetHeight = 2f;
        private CharacterController controller;
        private Transform sword;
        private Transform model, spine;
        private Vector3 standing;
        private Quaternion spineRest;
        private CombatantHealth health;
        private TrailRenderer trail;
        private Material trailMaterial;
        private float air, landing, recoil, fall, breath;
        private bool airborne;
        private Limb leftLeg, rightLeg, leftArm, rightArm;
        private float phase, motion, start, contact, duration;
        private bool heavy;

        private sealed class Limb
        {
            public readonly Transform upper, lower, end;
            private readonly Quaternion upperRest, lowerRest;

            public Limb(Transform[] bones, string type, string side, string tip)
            {
                upper = System.Array.Find(bones, t => t.name == "Upper" + type + side);
                lower = System.Array.Find(bones, t => t.name == "Lower" + type + side);
                end = System.Array.Find(bones, t => t.name == tip + side);
                if (upper && lower)
                {
                    upperRest = upper.localRotation;
                    lowerRest = lower.localRotation;
                }
            }

            public bool Valid => upper && lower && end;

            public void Step(Vector3 axis, float swing, float bend)
            {
                upper.localRotation = upperRest;
                lower.localRotation = lowerRest;
                upper.rotation = Quaternion.AngleAxis(-swing, axis) * upper.rotation;
                lower.rotation = Quaternion.AngleAxis(bend, axis) * lower.rotation;
            }

            public void Aim(Transform actor, Vector3 arm, Vector3 forearm)
            {
                upper.localRotation = upperRest;
                lower.localRotation = lowerRest;
                upper.rotation = Quaternion.FromToRotation(lower.position - upper.position,
                    actor.TransformDirection(arm)) * upper.rotation;
                lower.rotation = Quaternion.FromToRotation(end.position - lower.position,
                    actor.TransformDirection(forearm)) * lower.rotation;
            }
        }

        private void Awake()
        {
            GameObject modelPrefab = Resources.Load<GameObject>(resourcePath);
            if (modelPrefab == null)
            {
                Debug.LogError($"PlayerModelVisual: model was not found at Resources/{resourcePath}.", this);
                return;
            }

            GameObject visual = Instantiate(modelPrefab, transform);
            visual.name = "EzioVisual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogError("PlayerModelVisual: imported model has no renderers.", this);
                return;
            }

            Bounds bounds = GetCombinedBounds(renderers);
            if (bounds.size.y <= 0.001f)
            {
                Debug.LogError("PlayerModelVisual: imported model has invalid height.", this);
                return;
            }

            float scale = targetHeight * transform.lossyScale.y / bounds.size.y;
            visual.transform.localScale = Vector3.one * scale;
            bounds = GetCombinedBounds(renderers);
            Vector3 localCenter = transform.InverseTransformPoint(bounds.center);
            visual.transform.localPosition -= localCenter;
            // Awake can run before or after the spawner applies the half-scale capsule.
            float localHeight = bounds.size.y / transform.lossyScale.y;
            visual.transform.localPosition += Vector3.up * ((localHeight - targetHeight) * .5f - .05f);

            MeshRenderer oldRenderer = GetComponent<MeshRenderer>();
            if (oldRenderer != null) oldRenderer.enabled = false;
            var bones = visual.GetComponentsInChildren<Transform>(true);
            model = visual.transform;
            standing = model.localPosition;
            spine = System.Array.Find(bones, t => t.name == "Spine");
            if (spine) spineRest = spine.localRotation;
            leftLeg = new Limb(bones, "Leg", ".L", "Foot");
            rightLeg = new Limb(bones, "Leg", ".R", "Foot");
            leftArm = new Limb(bones, "Arm", ".L", "Hand");
            rightArm = new Limb(bones, "Arm", ".R", "Hand");
            if (rightArm.Valid)
            {
                sword = CombatProps.Sword(rightArm.end, targetHeight * transform.lossyScale.y);
                var tip = new GameObject("Slash").transform;
                tip.SetParent(sword, false);
                tip.localPosition = Vector3.up * .57f;
                trail = tip.gameObject.AddComponent<TrailRenderer>();
                trail.emitting = false;
                trailMaterial = new Material(Shader.Find("Sprites/Default"));
                trail.sharedMaterial = trailMaterial;
                trail.minVertexDistance = .012f;
                trail.numCapVertices = 3;
                trail.numCornerVertices = 4;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.endWidth = 0;
            }
        }

        // ForestEnemySpawner adds the controller after the prefab's Awake.
        private void Start()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<CombatantHealth>();
        }

        private void OnDestroy()
        {
            if (trailMaterial) Destroy(trailMaterial);
        }

        public void Swing(bool strong, float startup, float length)
        {
            heavy = strong;
            start = Time.time;
            contact = Mathf.Max(.001f, startup);
            duration = Mathf.Max(contact + .001f, length);
            if (!trail) return;
            trail.Clear();
            trail.time = Mathf.Min(length * .36f, strong ? .22f : .15f);
            trail.startWidth = targetHeight * transform.lossyScale.y * (strong ? .32f : .19f);
            trail.startColor = strong ? new Color(1,.92f,.53f,.96f) : new Color(.8f,1,1,.9f);
            trail.endColor = strong ? new Color(1,.29f,.04f,0) : new Color(.03f,.6f,1,0);
        }

        private void LateUpdate()
        {
            if (leftLeg == null || Time.deltaTime <= 0) return;
            bool dead = health && health.IsDead;
            float sinceHit = health ? Time.time - health.LastHitTime : float.PositiveInfinity;
            bool jumping = !dead && controller && controller.enabled && !controller.isGrounded;
            if (airborne && !jumping && !dead) landing = air;
            airborne = jumping;
            air = Mathf.MoveTowards(air, jumping ? 1 : 0, Time.deltaTime * 8);
            landing = Mathf.MoveTowards(landing, 0, Time.deltaTime * 5);
            recoil = Mathf.SmoothStep(0,1,sinceHit/.065f) * (1-Mathf.SmoothStep(0,1,(sinceHit-.065f)/.24f));
            fall = dead ? Mathf.SmoothStep(0,1,sinceHit/.58f) : 0;
            if (dead) duration = 0;
            float speed = !dead && controller && controller.enabled && controller.isGrounded
                ? Vector3.ProjectOnPlane(controller.velocity, Vector3.up).magnitude : 0f;
            motion = Mathf.MoveTowards(motion, Mathf.Clamp01(speed / 5f), Time.deltaTime * 9f);
            phase = Mathf.Repeat(phase + Mathf.Min(speed * 3.6f, 20f) * Time.deltaTime, 2f * Mathf.PI);
            float stride = Mathf.Sin(phase) * motion;
            float knee = Mathf.Cos(phase) * motion;
            breath = Mathf.Sin(Time.time*2.75f) * (1-motion) * (1-air) * (1-fall);
            float crouch = landing * (1-landing) * 4;
            model.localRotation = Quaternion.Euler(-86*fall,0,6*fall);
            model.localPosition = model.localRotation * standing +
                new Vector3(0,-.68f*fall-.055f*crouch,-.1f*recoil-.24f*fall);
            if (spine)
            {
                spine.localRotation = spineRest;
                spine.rotation = Quaternion.AngleAxis(2.6f*breath+9*air+12*crouch-20*recoil,model.right)
                    * Quaternion.AngleAxis(7*recoil,model.forward) * spine.rotation;
            }
            if (leftLeg.Valid && rightLeg.Valid)
            {
                float bend = 20*crouch + 11*fall;
                leftLeg.Step(model.right, 36*stride+48*air+bend, 42*Mathf.Max(0,knee)+65*air+2*bend);
                rightLeg.Step(model.right, -36*stride+9*air+bend, 42*Mathf.Max(0,-knee)+46*air+2*bend);
            }

            if (sword)
            {
                float elapsed = Time.time - start;
                PoseArms(stride,elapsed);
                trail.emitting = elapsed >= contact*.36f && elapsed < contact + (duration-contact)*.38f;
                if (dead && trail.positionCount > 0) trail.Clear();
            }
        }

        private void PoseArms(float stride, float elapsed)
        {
            float wind = 0, hit = 0, follow = 0;
            if (elapsed < duration)
            {
                float t = elapsed / contact;
                float recovery = Mathf.InverseLerp(contact, duration, elapsed);
                hit = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.38f,1,t));
                wind = Mathf.SmoothStep(0,1,t/.38f) * (1-hit);
                follow = Mathf.SmoothStep(0,1,recovery/.34f);
                hit *= 1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.34f,1,recovery));
            }
            if (leftArm.Valid)
                leftArm.Aim(model, new Vector3(-.32f-air-.6f*fall,-1+.6f*air,-stride*.62f-hit*.55f+recoil),
                    new Vector3(-.25f+recoil,-.76f+recoil,.46f-stride*.5f+.12f*breath));

            Vector3 arm = new(.35f+.65f*air+fall,-1,stride*.6f-.45f*recoil);
            Vector3 fore = new(.23f,-.65f+.08f*breath,.7f+stride*.4f-.65f*fall);
            arm = Vector3.Lerp(arm, heavy ? new Vector3(.7f,1,-.25f) : new Vector3(1,.05f,-.6f), wind);
            fore = Vector3.Lerp(fore, heavy ? new Vector3(.4f,.6f,-1) : new Vector3(1,.45f,.1f), wind);
            arm = Vector3.Lerp(arm, new Vector3(-.32f-follow*.55f,heavy ? .1f-follow*.8f : -.18f,1),hit);
            fore = Vector3.Lerp(fore, new Vector3(-.2f-follow*.65f,-follow*.48f,1),hit);
            rightArm.Aim(model,arm,fore);
            Transform hand = rightArm.end;
            sword.position = hand.position + (hand.position-rightArm.lower.position)*.58f;
            float sweep = (heavy ? 24f : 78f)*wind - (heavy ? 12f : 68f)*follow*hit;
            float tilt = 51f + (heavy ? -88f : 9f)*wind + (39f + (heavy ? 26f : 12f)*follow)*hit;
            sword.rotation = model.rotation * Quaternion.Euler(0,sweep+72*fall,0)
                * Quaternion.Euler(tilt+3*breath+16*air+37*fall,0,0);
        }

        private static Bounds GetCombinedBounds(Renderer[] renderers)
        {
            // Imported animation bounds can include empty space below the feet.
            var baked = new Mesh();
            Bounds bounds = default;
            bool first = true;
            foreach (var renderer in renderers)
            {
                if (renderer is SkinnedMeshRenderer skin && skin.sharedMesh)
                {
                    skin.BakeMesh(baked, false);
                    foreach (Vector3 point in baked.vertices)
                    {
                        // The baked vertices already contain the skin scale.
                        Vector3 world = skin.transform.position + skin.transform.rotation * point;
                        if (first) bounds = new Bounds(world, Vector3.zero);
                        else bounds.Encapsulate(world);
                        first = false;
                    }
                }
                else
                {
                    if (first) bounds = renderer.bounds;
                    else bounds.Encapsulate(renderer.bounds);
                    first = false;
                }
            }
            Destroy(baked);
            return bounds;
        }
    }
}

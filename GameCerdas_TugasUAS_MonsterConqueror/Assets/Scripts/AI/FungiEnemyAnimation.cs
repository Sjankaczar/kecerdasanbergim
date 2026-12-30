using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace MonsterConqueror.AI
{
    /// <summary>Procedural locomotion and distinct attacks for the unrigged fungal enemies.</summary>
    [DisallowMultipleComponent]
    public sealed class FungiEnemyAnimation : MonoBehaviour
    {
        private sealed class Leg
        {
            public Transform thigh;
            public Transform shin;
            public Quaternion thighRest;
            public Quaternion shinRest;
        }

        private readonly Dictionary<Transform, Quaternion> boneRest = new Dictionary<Transform, Quaternion>();
        private readonly Leg[] legs = new Leg[2];
        private Transform visual;
        private Transform chest;
        private Transform head;
        private Transform jaw;
        private Transform leftArm;
        private Transform rightArm;
        private Animator animator;
        private NavMeshAgent agent;
        private EnemyCombatAI combat;
        private Vector3 basePosition;
        private Quaternion baseRotation;
        private Vector3 baseScale;
        private Bounds visualBounds;
        private float localHeight;
        private float localDepth;
        private float phase;
        private float attackStarted = float.NegativeInfinity;
        private float attackDuration;
        private float attackWindup;
        private bool isPlant;
        private bool isBoss;
        private bool isGuardian;
        private bool projectileLaunched;
        private Transform projectile;
        private Vector3 projectileStart;
        private Vector3 projectileEnd;
        private float projectileStarted;
        private float projectileDuration;
        private Material sporeMaterial;
        private static Material sharedTrailMaterial;

        public void Bind(Transform model)
        {
            visual = model;
            if (visual == null) return;

            agent = GetComponentInParent<NavMeshAgent>();
            combat = GetComponent<EnemyCombatAI>();
            animator = visual.GetComponentInChildren<Animator>(true);
            visualBounds = ForestEnemySpawner.GetVisualBounds(visual.gameObject);
            basePosition = visual.localPosition;
            baseRotation = visual.localRotation;
            baseScale = visual.localScale;
            localHeight = visualBounds.size.y / Mathf.Max(0.001f, Mathf.Abs(visual.lossyScale.y));
            localDepth = visualBounds.size.z / Mathf.Max(0.001f, Mathf.Abs(visual.lossyScale.z));

            string modelName = visual.name.ToLowerInvariant();
            isPlant = modelName.Contains("capmauler") || modelName.Contains("carnivorousplant");
            isBoss = modelName.Contains("fungiboss") || transform.name.StartsWith("Fungi_Boss");
            isGuardian = modelName.Contains("sentinel") || transform.name.StartsWith("Fungi_Guardian");

            CaptureBone("Thigh_L");
            CaptureBone("Shin_L");
            CaptureBone("Foot_L");
            CaptureBone("Thigh_R");
            CaptureBone("Shin_R");
            CaptureBone("Foot_R");
            chest = CaptureBone("Chest");
            head = CaptureBone("Head");
            jaw = CaptureBone("Jaw");
            leftArm = CaptureBone("Arm_L");
            rightArm = CaptureBone("Arm_R");

            Transform leftThigh = FindDeep(visual, "Thigh_L");
            Transform rightThigh = FindDeep(visual, "Thigh_R");
            if (leftThigh != null && rightThigh != null)
            {
                legs[0] = new Leg { thigh = leftThigh, shin = FindDeep(visual, "Shin_L"), thighRest = leftThigh.localRotation };
                legs[1] = new Leg { thigh = rightThigh, shin = FindDeep(visual, "Shin_R"), thighRest = rightThigh.localRotation };
                if (legs[0].shin != null) legs[0].shinRest = legs[0].shin.localRotation;
                if (legs[1].shin != null) legs[1].shinRest = legs[1].shin.localRotation;
            }
            else
            {
                CreateProceduralLegs();
            }
        }

        public float AttackWindup(float distance)
        {
            return isPlant ? Mathf.Clamp(0.32f + distance / 18f, 0.48f, 0.9f) : 0.48f;
        }

        public void PlayAttack(float windup = 0f)
        {
            if (visual == null) return;
            attackStarted = Time.time;
            attackWindup = Mathf.Max(0.35f, windup);
            attackDuration = Mathf.Clamp(attackWindup + (isBoss ? 0.55f : 0.34f), 0.72f, 1.55f);
            projectileLaunched = false;
            if (projectile != null)
            {
                if (Application.isPlaying) Destroy(projectile.gameObject);
                else DestroyImmediate(projectile.gameObject);
                projectile = null;
            }
        }

        private Transform CaptureBone(string boneName)
        {
            Transform bone = FindDeep(visual, boneName);
            if (bone != null && !boneRest.ContainsKey(bone)) boneRest.Add(bone, bone.localRotation);
            return bone;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private void CreateProceduralLegs()
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0 || localHeight < 0.1f) return;
            Material stem = null;
            foreach (Renderer renderer in renderers)
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null) continue;
                    if (stem == null || material.name.ToLowerInvariant().Contains("stem")) stem = material;
                    if (material.name.ToLowerInvariant().Contains("stem")) break;
                }
                if (stem != null && stem.name.ToLowerInvariant().Contains("stem")) break;
            }
            if (stem == null) stem = renderers[0].sharedMaterial;

            Vector3 center = visual.InverseTransformPoint(visualBounds.center);
            float width = visualBounds.size.x / Mathf.Max(0.001f, Mathf.Abs(visual.lossyScale.x));
            float bottom = center.y - localHeight * 0.5f;
            float upperLength = localHeight * 0.105f;
            float lowerLength = localHeight * 0.105f;
            float legRadius = Mathf.Clamp(localHeight * 0.055f, 0.035f, 0.15f);
            float footLength = Mathf.Clamp(localHeight * 0.18f, 0.12f, 0.42f);
            float footWidth = Mathf.Clamp(width * 0.24f, legRadius * 2f, 0.32f);
            Vector3 hips = new Vector3(width * 0.17f,
                bottom + upperLength + lowerLength + footLength * 0.84f, center.z);

            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? -1f : 1f;
                Transform thigh = new GameObject(side == 0 ? "Procedural_Leg_L" : "Procedural_Leg_R").transform;
                thigh.SetParent(visual, false);
                thigh.localPosition = hips + Vector3.right * (sign * width * 0.16f);
                CreateCapsule(thigh, "Thigh", Vector3.down * (upperLength * 0.5f), legRadius, upperLength, stem);

                Transform shin = new GameObject("Shin").transform;
                shin.SetParent(thigh, false);
                shin.localPosition = Vector3.down * upperLength;
                CreateCapsule(shin, "ShinMesh", Vector3.down * (lowerLength * 0.5f), legRadius * 0.82f, lowerLength, stem);
                CreateFoot(shin, footLength, footWidth, legRadius, stem);
                legs[side] = new Leg { thigh = thigh, shin = shin, thighRest = thigh.localRotation, shinRest = shin.localRotation };
            }
        }

        private static void CreateCapsule(Transform parent, string name, Vector3 localPosition, float radius,
            float length, Material material)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = localPosition;
            piece.transform.localRotation = Quaternion.identity;
            piece.transform.localScale = new Vector3(radius * 2f, length * 0.5f, radius * 2f);
            Collider collider = piece.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            Renderer renderer = piece.GetComponent<Renderer>();
            if (renderer != null && material != null) renderer.sharedMaterial = material;
        }

        private static void CreateFoot(Transform parent, float length, float width, float height, Material material)
        {
            GameObject foot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            foot.name = "RootFoot";
            foot.transform.SetParent(parent, false);
            foot.transform.localPosition = Vector3.down * (length * 0.48f) + Vector3.forward * (length * 0.1f);
            foot.transform.localRotation = Quaternion.identity;
            foot.transform.localScale = new Vector3(width, height * 0.8f, length);
            Collider collider = foot.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            Renderer renderer = foot.GetComponent<Renderer>();
            if (renderer != null && material != null) renderer.sharedMaterial = material;
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            float speed = agent != null ? agent.velocity.magnitude : 0f;
            float walk = Mathf.Clamp01(speed / Mathf.Max(0.2f, agent != null ? agent.speed : 1.8f));
            phase += Time.deltaTime * Mathf.Lerp(1.8f, 8.5f, walk);

            float elapsed = Time.time - attackStarted;
            bool attacking = elapsed >= 0f && elapsed < attackDuration;
            float attack = attacking ? Mathf.Clamp01(elapsed / Mathf.Max(0.01f, attackDuration)) : 0f;

            foreach (KeyValuePair<Transform, Quaternion> pair in boneRest)
                if (pair.Key != null) pair.Key.localRotation = pair.Value;

            float gait = walk * Mathf.Sin(phase);
            float bob = walk * Mathf.Abs(Mathf.Sin(phase * 2f)) * localHeight * 0.025f;
            float pitch = walk * Mathf.Sin(phase) * 2f;
            if (attacking)
            {
                if (isPlant)
                {
                    float windup = attack < 0.38f ? Mathf.SmoothStep(0f, 1f, attack / 0.38f) : 1f;
                    float thrust = attack >= 0.38f ? 1f - Mathf.SmoothStep(0.38f, 0.68f, attack) : 0f;
                    pitch += Mathf.Lerp(10f, -26f, thrust) * windup;
                    bob += localHeight * 0.06f * thrust;
                    if (!projectileLaunched && elapsed >= 0.18f)
                    {
                        projectileLaunched = true;
                        LaunchSpore(Mathf.Max(0.16f, attackWindup - 0.18f));
                    }
                }
                else if (isBoss)
                {
                    float raise = attack < 0.42f ? Mathf.SmoothStep(0f, 1f, attack / 0.42f) : 1f;
                    float slam = attack >= 0.42f ? Mathf.Sin(Mathf.Clamp01((attack - 0.42f) / 0.42f) * Mathf.PI) : 0f;
                    pitch += 18f * raise - 36f * slam;
                    bob -= localHeight * 0.08f * slam;
                    PoseArm(leftArm, 55f * raise - 75f * slam, -18f);
                    PoseArm(rightArm, 55f * raise - 75f * slam, 18f);
                }
                else if (isGuardian)
                {
                    float sweep = Mathf.Sin(attack * Mathf.PI * 2f);
                    pitch -= 8f * Mathf.Sin(attack * Mathf.PI);
                    PoseArm(leftArm, -18f + 68f * Mathf.Max(0f, sweep), -32f * sweep);
                    PoseArm(rightArm, -18f + 68f * Mathf.Max(0f, -sweep), 32f * sweep);
                }
                else
                {
                    float hop = Mathf.Sin(attack * Mathf.PI);
                    pitch += Mathf.Lerp(-12f, 24f, Mathf.SmoothStep(0f, 1f, attack));
                    bob += localHeight * 0.12f * hop;
                    if (head != null) PoseBone(head, Quaternion.Euler(-14f * hop, 0f, 0f));
                    if (jaw != null) PoseBone(jaw, Quaternion.Euler(-20f * hop, 0f, 0f));
                }
            }

            visual.localPosition = basePosition + Vector3.up * bob;
            visual.localRotation = baseRotation * Quaternion.Euler(pitch, 0f, walk * Mathf.Sin(phase * 0.5f) * 1.6f);
            visual.localScale = baseScale * (1f + walk * Mathf.Sin(phase * 2f) * 0.012f);

            AnimateLegs(gait, walk, attacking, attack);
            if (chest != null && !attacking)
                PoseBone(chest, Quaternion.Euler(Mathf.Sin(Time.time * 1.7f) * 1.1f, 0f, 0f));
            if (!attacking)
            {
                PoseArm(leftArm, -gait * 18f, 0f);
                PoseArm(rightArm, gait * 18f, 0f);
            }
            UpdateProjectile();
        }

        private void AnimateLegs(float gait, float walk, bool attacking, float attack)
        {
            for (int side = 0; side < legs.Length; side++)
            {
                Leg leg = legs[side];
                if (leg == null || leg.thigh == null) continue;
                float sign = side == 0 ? -1f : 1f;
                float swing = Mathf.Sin(phase + side * Mathf.PI) * 30f * walk;
                float knee = Mathf.Max(0f, Mathf.Sin(phase + side * Mathf.PI)) * 28f * walk;
                if (attacking && !isPlant)
                {
                    float strike = Mathf.Sin(attack * Mathf.PI);
                    swing += (isBoss ? 22f : 34f) * strike * sign;
                    knee += (isBoss ? 8f : 22f) * strike;
                }
                leg.thigh.localRotation = leg.thighRest * Quaternion.Euler(swing, 0f, 0f);
                if (leg.shin != null)
                    leg.shin.localRotation = leg.shinRest * Quaternion.Euler(-knee, 0f, 0f);
            }
        }

        private void PoseArm(Transform bone, float x, float z)
        {
            if (bone == null) return;
            PoseBone(bone, Quaternion.Euler(x, 0f, z));
        }

        private void PoseBone(Transform bone, Quaternion offset)
        {
            if (bone != null && boneRest.TryGetValue(bone, out Quaternion rest))
                bone.localRotation = rest * offset;
        }

        private void LaunchSpore(float flightDuration)
        {
            Transform target = combat != null && combat.Victim != null ? combat.Victim : null;
            if (target == null) return;
            Vector3 forward = visual.forward;
            projectileStart = visualBounds.center + Vector3.up * (visualBounds.size.y * 0.23f) + forward * (localDepth * Mathf.Abs(visual.lossyScale.z) * 0.38f);
            projectileEnd = target.position + Vector3.up * 0.55f;
            projectileDuration = flightDuration;
            projectileStarted = Time.time;

            GameObject spore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spore.name = "Fungi_Spore_Shot";
            Collider collider = spore.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            projectile = spore.transform;
            projectile.position = projectileStart;
            projectile.localScale = Vector3.one * Mathf.Clamp(localHeight * 0.09f, 0.12f, 0.34f);
            Renderer renderer = spore.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = GetSporeMaterial();

            TrailRenderer trail = spore.AddComponent<TrailRenderer>();
            trail.time = 0.18f;
            trail.startWidth = Mathf.Clamp(localHeight * 0.07f, 0.07f, 0.2f);
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.04f;
            trail.material = GetTrailMaterial();
            trail.startColor = new Color(0.42f, 1f, 0.35f, 0.85f);
            trail.endColor = new Color(0.2f, 0.85f, 1f, 0f);
        }

        private void UpdateProjectile()
        {
            if (projectile == null) return;
            float t = Mathf.Clamp01((Time.time - projectileStarted) / Mathf.Max(0.01f, projectileDuration));
            Vector3 position = Vector3.Lerp(projectileStart, projectileEnd, t);
            position.y += Mathf.Sin(t * Mathf.PI) * Mathf.Min(0.7f, localHeight * 0.12f);
            projectile.position = position;
            projectile.Rotate(Vector3.one * (360f * Time.deltaTime), Space.Self);
            if (t >= 1f)
            {
                Destroy(projectile.gameObject);
                projectile = null;
            }
        }

        private Material GetSporeMaterial()
        {
            if (sporeMaterial != null) return sporeMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) return null;
            sporeMaterial = new Material(shader) { name = "Runtime_Fungi_Spore_Glow" };
            Color glow = new Color(0.28f, 1f, 0.3f, 1f);
            sporeMaterial.color = glow;
            if (sporeMaterial.HasProperty("_EmissionColor"))
            {
                sporeMaterial.EnableKeyword("_EMISSION");
                sporeMaterial.SetColor("_EmissionColor", glow * 2.2f);
            }
            return sporeMaterial;
        }

        private static Material GetTrailMaterial()
        {
            if (sharedTrailMaterial != null) return sharedTrailMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
                Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            sharedTrailMaterial = shader != null ? new Material(shader) { name = "Runtime_Fungi_Spore_Trail" } : null;
            return sharedTrailMaterial;
        }

        private void OnDestroy()
        {
            if (projectile != null)
            {
                if (Application.isPlaying) Destroy(projectile.gameObject);
                else DestroyImmediate(projectile.gameObject);
            }
            if (sporeMaterial != null)
            {
                if (Application.isPlaying) Destroy(sporeMaterial);
                else DestroyImmediate(sporeMaterial);
            }
        }
    }
}

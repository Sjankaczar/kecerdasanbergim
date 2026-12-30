using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace MonsterConqueror.AI
{
    public sealed class LoveBombMonsterGait : MonoBehaviour
    {
        private sealed class LegMesh
        {
            public Mesh mesh;
            public Vector3[] rest;
            public Vector3[] posed;
            public Vector3[] visualPoints;
            public Matrix4x4 visualToMesh;
        }

        private readonly List<LegMesh> legs = new List<LegMesh>();
        private readonly Vector3[] soles = new Vector3[2];
        private readonly Vector3[] offsets = new Vector3[2];
        public string legName;
        [SerializeField] private AnimationClip idleClip, walkClip, punchRightClip, punchLeftClip;
        private float walkTime;
        private AnimationClip currentClip;
        private Transform[] parts;
        private Pose[] previousPose;
        private float blendTime;
        private Transform visual;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private float height;
        private float impact = float.NegativeInfinity, windup;
        private bool bothHands, prepared, posing;
        private int strikingSide;
        private readonly Transform[] gloves = new Transform[2];
        private readonly Quaternion[] gloveOffsets = new Quaternion[2];
        private Vector3 gloveCenter;
        private float gloveScale;
        private Mesh body;
        private Vector3[] restBody, posedBody, restNormals, posedNormals;
        private readonly List<int>[] arms = { new(), new() };
        private bool queen;
        private float idlePhase;
        private float baseY;
        private Collider ground;
        private NavMeshAgent agent;
        private float center;
        private float hipHeight;
        private float stride;
        private float lift;
        private float phase;
        private float motion;

        private void Start()
        {
            if (visual == null)
                Configure(null, GetComponentInParent<NavMeshAgent>());
        }

        public GameObject primaryEffect, secondaryEffect;
        private bool alternate;

        public void PreparePunch(float delay, bool heavy)
        {
            prepared = true;
            strikingSide = alternate ? 0 : 1;
            bothHands = heavy;
            windup = delay;
            impact = Time.time + delay;
        }

        public void Strike(float delay = 0f)
        {
            if (!prepared || delay > 0f) PreparePunch(delay, false);
            prepared = false;
            impact = Time.time + delay;
            var effect = alternate && secondaryEffect ? secondaryEffect : primaryEffect;
            alternate = !alternate;
            if (effect && agent)
                Instantiate(effect, agent.transform.position, Quaternion.identity, agent.transform.parent);
        }

        public void Configure(Collider terrain, NavMeshAgent navigation)
        {
            visual = transform;
            ground = terrain;
            agent = navigation;
            restPosition = visual.localPosition;
            restRotation = visual.localRotation;
            idlePhase = (GetEntityId().GetHashCode() % 31) * 0.2f;
            Bounds bounds = GetComponentInChildren<Renderer>().bounds;
            foreach (var renderer in GetComponentsInChildren<Renderer>())
                bounds.Encapsulate(renderer.bounds);
            height = agent ? agent.height : bounds.size.y;
            stride = Mathf.Min(height * 0.36f, 1.25f);
            if (idleClip && walkClip && punchRightClip && punchLeftClip)
            {
                // Only animate the FBX children. Navigation and combat own the actor root.
                parts = new Transform[visual.childCount];
                previousPose = new Pose[parts.Length];
                for (int i = 0; i < parts.Length; i++) parts[i] = visual.GetChild(i);
                currentClip = idleClip;
                idleClip.SampleAnimation(gameObject, 0);
                return;
            }
            ConfigureHands(bounds);
            baseY = bounds.min.y;
            lift = stride * 0.25f;
            center = visual.InverseTransformPoint(bounds.center).x;
            hipHeight = float.NegativeInfinity;
            Bounds[] footBounds = new Bounds[2];
            bool[] foundFoot = new bool[2];

            foreach (MeshFilter filter in visual.GetComponentsInChildren<MeshFilter>())
            {
                if ((filter.name != legName && filter.name != "Sphere") ||
                    filter.sharedMesh == null || !filter.sharedMesh.isReadable)
                    continue;

                Mesh mesh = Instantiate(filter.sharedMesh);
                mesh.MarkDynamic();
                filter.sharedMesh = mesh;
                Vector3[] points = mesh.vertices;
                Matrix4x4 toVisual = visual.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                LegMesh leg = new LegMesh
                {
                    mesh = mesh, rest = points, posed = new Vector3[points.Length],
                    visualPoints = new Vector3[points.Length], visualToMesh = toVisual.inverse
                };
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 point = toVisual.MultiplyPoint3x4(points[i]);
                    leg.visualPoints[i] = point;
                    hipHeight = Mathf.Max(hipHeight, point.y);
                    int side = point.x < center ? 0 : 1;
                    if (foundFoot[side])
                        footBounds[side].Encapsulate(point);
                    else
                    {
                        footBounds[side] = new Bounds(point, Vector3.zero);
                        foundFoot[side] = true;
                    }
                }
                legs.Add(leg);
            }

            enabled = foundFoot[0] && foundFoot[1];
            for (int side = 0; side < soles.Length; side++)
            {
                Bounds foot = footBounds[side];
                soles[side] = new Vector3(foot.center.x, foot.min.y, foot.center.z);
            }
            if (enabled)
                UpdateFeet();
        }

        private void LateUpdate()
        {
            float speed = agent && agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
            if (parts != null)
            {
                PlayBakedPose(speed, Time.time, Time.deltaTime);
                return;
            }
            motion = Mathf.MoveTowards(motion, Mathf.Clamp01(speed / 0.65f), Time.deltaTime * 6f);
            phase = Mathf.Repeat(phase + speed * Time.deltaTime / (stride * 2f), 1f);
            float remaining = impact - Time.time;
            float pull = windup > 0 ? Mathf.SmoothStep(0,1, (windup-remaining)/(windup*.55f)) : 0;
            float punch = Mathf.SmoothStep(0,1,1-remaining/.16f);
            pull *= 1-punch;
            punch *= 1-Mathf.SmoothStep(0,1,(-remaining-.055f)/.32f);
            float lunge = punch - .42f*pull;
            PoseHands(pull,punch);
            float cycle = phase * 2f * Mathf.PI;
            float breath = Mathf.Sin(Time.time * 2.7f + idlePhase);
            float bob = Mathf.Lerp(breath * 0.008f, Mathf.Abs(Mathf.Sin(cycle)) * 0.024f, motion);
            float twist = bothHands ? 0 : (strikingSide == 1 ? -14f : 14f) * lunge;
            visual.localRotation = Quaternion.Euler(7f * lunge, twist + 4f * motion * Mathf.Sin(cycle),
                2f * motion * Mathf.Cos(cycle)) * restRotation;
            visual.localPosition = restPosition;
            if (agent)
            {
                Vector3 origin = agent.transform.position;
                visual.position += Vector3.up * (Floor(origin) - origin.y);
            }
            visual.position += Vector3.up * (bob * height);
            UpdateFeet();
        }

        private void PlayBakedPose(float speed, float now, float delta)
        {
            float untilHit = impact - now;
            AnimationClip punch = strikingSide == 1 ? punchRightClip : punchLeftClip;
            // Blender contact poses: 132 - 121 and 165 - 155, sampled at 24 fps.
            float contact = (strikingSide == 1 ? 11f : 10f) / punch.frameRate;
            bool attacking = untilHit >= contact - punch.length;
            AnimationClip clip;
            float time;
            if (attacking)
            {
                clip = punch;
                time = untilHit > 0 && windup > 0
                    ? contact * Mathf.Clamp01(1f - untilHit / windup)
                    : contact - untilHit;
            }
            else if (speed > 0.05f)
            {
                clip = walkClip;
                // Match the original gait cadence at patrol and chase speeds.
                float distance = Mathf.Max(0.01f, 2f * stride);
                walkTime = Mathf.Repeat(walkTime + delta * speed * clip.length / distance, clip.length);
                time = walkTime;
            }
            else
            {
                clip = idleClip;
                time = Mathf.Repeat(now, clip.length);
            }

            if (currentClip != clip)
            {
                for (int i = 0; i < parts.Length; i++)
                    previousPose[i] = new Pose(parts[i].localPosition, parts[i].localRotation);
                currentClip = clip;
                blendTime = 0.1f;
            }
            clip.SampleAnimation(gameObject, time);
            blendTime = Mathf.Max(0, blendTime - delta);
            if (attacking) blendTime = Mathf.Min(blendTime, Mathf.Max(0, untilHit));
            if (blendTime <= 0) return;
            float weight = blendTime / 0.1f;
            for (int i = 0; i < parts.Length; i++)
            {
                Transform part = parts[i];
                part.SetLocalPositionAndRotation(
                    Vector3.Lerp(part.localPosition, previousPose[i].position, weight),
                    Quaternion.Slerp(part.localRotation, previousPose[i].rotation, weight));
            }
        }

        private void ConfigureHands(Bounds bounds)
        {
            if (legName != "Legs")
            {
                // FBX conversion can reverse left and right. Match the authored fists by position.
                gloveCenter = visual.InverseTransformPoint(bounds.center);
                gloveScale = bounds.size.y / Mathf.Abs(visual.lossyScale.y);
                foreach (Transform child in visual)
                {
                    if (child.name != "Love Glove Kiri" && child.name != "Love Glove Kanan") continue;
                    int index = child.localPosition.x < gloveCenter.x ? 0 : 1;
                    gloves[index] = child;
                    // The Blender mesh already includes the resting tilt.
                    Quaternion rest = Quaternion.Euler(-10, 0, -(index * 2 - 1) * 12);
                    gloveOffsets[index] = Quaternion.Inverse(rest) * child.localRotation;
                }
                for (int i=0; i<2; i++)
                {
                    if (gloves[i]) continue;
                    gloves[i] = CombatProps.Glove(visual, i*2-1);
                    gloveOffsets[i] = Quaternion.identity;
                    gloves[i].localScale = Vector3.one * (.225f * gloveScale);
                }
                PoseHands(0,0);
                return;
            }

            var filter = GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable) return;
            body = Instantiate(filter.sharedMesh);
            body.MarkDynamic();
            filter.sharedMesh = body;
            restBody = body.vertices;
            posedBody = body.vertices;
            restNormals = body.normals;
            posedNormals = body.normals;
            queen = body.bounds.max.y > 2.9f;
            // LoveBombEnemyFactory.Part emits 9 rings of 12 vertices, or 3 of 5
            // for gems. Select whole pieces so petals and fingers stay intact.
            for (int i=0; i+15<=restBody.Length;)
            {
                int count = (restBody[i]-restBody[i+6]).sqrMagnitude < .000001f ? 108 : 15;
                if (i+count>restBody.Length) break;
                Vector3 p = Vector3.zero;
                for (int j=i; j<i+count; j++) p += restBody[j];
                p /= count;
                bool arm = queen ? Mathf.Abs(p.x)>.5f && p.y>1.45f && p.y<1.8f
                                 : Mathf.Abs(p.x)>.8f && p.y<1.35f;
                if (arm)
                    for (int j=i; j<i+count; j++) arms[p.x<0 ? 0 : 1].Add(j);
                i += count;
            }
        }

        private void PoseHands(float pull, float punch)
        {
            if (body && !posing && pull==0 && punch==0) return;
            for (int i=0;i<2;i++)
            {
                int side = i*2-1;
                float amount = bothHands || i==strikingSide ? punch-.48f*pull : -.18f*punch;
                if (gloves[i])
                {
                    float bob = .023f*Mathf.Sin(Time.time*4+idlePhase+i*Mathf.PI);
                    gloves[i].localPosition = gloveCenter + gloveScale *
                        new Vector3(side*(.355f-.165f*amount),bob+.045f*amount,.14f+.46f*amount);
                    gloves[i].localRotation = Quaternion.Euler(-10, -side*18*amount, -side*12) * gloveOffsets[i];
                }
                else if (body)
                {
                    Vector3 pivot = queen ? new Vector3(side*.34f,1.78f,0) : new Vector3(side*.85f,1.46f,0);
                    Quaternion rotation = queen ? Quaternion.Euler(0,-side*64*amount,0)
                        : Quaternion.Euler(-58*amount,-side*21*amount,0);
                    foreach (int j in arms[i])
                    {
                        posedBody[j] = pivot + rotation*(restBody[j]-pivot);
                        posedNormals[j] = rotation*restNormals[j];
                    }
                }
            }
            if (!body) return;
            posing = pull!=0 || punch!=0;
            body.vertices = posedBody;
            body.normals = posedNormals;
            body.RecalculateBounds();
        }

        private float Floor(Vector3 point)
        {
            if (ground && ground.Raycast(new Ray(point + Vector3.up * height, Vector3.down),
                out RaycastHit hit, height * 3f))
                return hit.point.y;
            return agent ? agent.transform.position.y : baseY;
        }

        private void UpdateFeet()
        {
            for (int side = 0; side < soles.Length; side++)
            {
                float step = Mathf.Repeat(phase + side * 0.5f, 1f);
                float forward = (Mathf.PingPong(step * 2f, 1f) - 0.5f) * stride * motion;
                float up = step < 0.5f ? Mathf.Sin(step * 2f * Mathf.PI) * lift * motion : 0f;
                Vector3 rest = visual.TransformPoint(soles[side]);
                Vector3 target = rest + (agent ? agent.transform.forward : transform.forward) * forward;
                target.y = Floor(target) + up;
                offsets[side] = visual.InverseTransformVector(target - rest);
            }

            foreach (LegMesh leg in legs)
            {
                for (int i = 0; i < leg.rest.Length; i++)
                {
                    Vector3 point = leg.visualPoints[i];
                    int side = point.x < center ? 0 : 1;
                    float weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(soles[side].y, hipHeight, point.y));
                    leg.posed[i] = leg.rest[i] + leg.visualToMesh.MultiplyVector(offsets[side] * weight);
                }
                leg.mesh.vertices = leg.posed;
                leg.mesh.RecalculateBounds();
            }
        }

        private void OnDestroy()
        {
            if (body)
            {
                if (Application.isPlaying) Destroy(body);
                else DestroyImmediate(body);
            }
            foreach (LegMesh leg in legs)
            {
                if (Application.isPlaying) Destroy(leg.mesh);
                else DestroyImmediate(leg.mesh);
            }
        }
    }
}

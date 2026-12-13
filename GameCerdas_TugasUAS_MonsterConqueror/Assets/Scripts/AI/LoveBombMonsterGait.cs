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
        private Transform visual;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private float height;
        private float attack;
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

        public void Strike()
        {
            attack = 1f;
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
            baseY = bounds.min.y;
            stride = Mathf.Min(height * 0.36f, 1.25f);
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
            motion = Mathf.MoveTowards(motion, Mathf.Clamp01(speed / 0.65f), Time.deltaTime * 6f);
            phase = Mathf.Repeat(phase + speed * Time.deltaTime / (stride * 2f), 1f);
            attack = Mathf.MoveTowards(attack, 0f, Time.deltaTime * 3.5f);
            float lunge = Mathf.Sin(attack * Mathf.PI);
            float cycle = phase * 2f * Mathf.PI;
            float breath = Mathf.Sin(Time.time * 2.7f + idlePhase);
            float bob = Mathf.Lerp(breath * 0.008f, Mathf.Abs(Mathf.Sin(cycle)) * 0.024f, motion);
            visual.localRotation = Quaternion.Euler(7f * lunge, 4f * motion * Mathf.Sin(cycle),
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
            foreach (LegMesh leg in legs)
            {
                if (Application.isPlaying) Destroy(leg.mesh);
                else DestroyImmediate(leg.mesh);
            }
        }
    }
}

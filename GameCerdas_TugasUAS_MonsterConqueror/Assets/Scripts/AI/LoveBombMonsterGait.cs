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
        private Transform visual;
        private Collider ground;
        private NavMeshAgent agent;
        private float center;
        private float hipHeight;
        private float stride;
        private float lift;
        private float phase;
        private float motion;

        public void Configure(GameObject model, string legName, Collider terrain, NavMeshAgent navigation)
        {
            visual = model.transform;
            ground = terrain;
            agent = navigation;
            stride = agent.height * 0.36f;
            lift = agent.height * 0.09f;
            center = visual.InverseTransformPoint(transform.position).x;
            hipHeight = float.NegativeInfinity;
            Bounds[] footBounds = new Bounds[2];
            bool[] foundFoot = new bool[2];

            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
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
                Bounds bounds = footBounds[side];
                soles[side] = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            }
            if (enabled)
                UpdateFeet();
        }

        private void LateUpdate()
        {
            float speed = agent.velocity.magnitude;
            motion = Mathf.MoveTowards(motion, Mathf.Clamp01(speed / 0.65f), Time.deltaTime * 6f);
            phase = Mathf.Repeat(phase + speed * Time.deltaTime / (stride * 2f), 1f);
            UpdateFeet();
        }

        private void UpdateFeet()
        {
            for (int side = 0; side < soles.Length; side++)
            {
                float step = Mathf.Repeat(phase + side * 0.5f, 1f);
                float forward = (Mathf.PingPong(step * 2f, 1f) - 0.5f) * stride * motion;
                float up = step < 0.5f ? Mathf.Sin(step * 2f * Mathf.PI) * lift * motion : 0f;
                Vector3 rest = visual.TransformPoint(soles[side]);
                Vector3 target = rest + transform.forward * forward;
                float floor = transform.position.y;
                if (ground != null && ground.Raycast(new Ray(target + Vector3.up * agent.height, Vector3.down),
                    out RaycastHit hit, agent.height * 3f))
                    floor = hit.point.y;
                target.y = floor + up;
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
                Destroy(leg.mesh);
        }
    }
}

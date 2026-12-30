using UnityEngine;

namespace MonsterConqueror.PCG
{
    public sealed class LoveBombEffect : MonoBehaviour
    {
        public enum Style { Petals, LoveBurst, CharmWave, GroundSlam }
        public Style style;
        public Mesh particle;
        public Material surface;
        private float age;
        private Vector3 scale;

        private void Start()
        {
            scale = transform.localScale;
            bool ambient = style == Style.Petals;
            var emitter = new GameObject("Blossoms");
            emitter.transform.SetParent(transform.parent,false);
            emitter.transform.position = transform.position + Vector3.up * (ambient ? 8f : 0.28f);
            var ps = emitter.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = ambient;
            main.duration = ambient ? 10f : 1f;
            main.startLifetime = ambient ? 10f : 0.85f;
            main.startSpeed = ambient ? 0f : 0.1f;
            main.startSize = ambient ? new ParticleSystem.MinMaxCurve(.09f,.21f) : new ParticleSystem.MinMaxCurve(.15f,.42f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
            main.prewarm = ambient;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = ambient ? 12 : 0;
            if (!ambient) emission.SetBursts(new[]{new ParticleSystem.Burst(0,28)});
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.rotation = new Vector3(90,0,0);
            shape.radius = ambient ? 12 : 0.65f;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(ambient ? .15f : 0f,ambient ? .45f : 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(ambient ? -1.1f : 1.4f,ambient ? -.85f : 3.1f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.22f,.22f);
            velocity.radial = new ParticleSystem.MinMaxCurve(ambient ? 0 : 2,ambient ? 0 : 3);
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-3f,3f);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = particle;
            renderer.sharedMaterial = surface;
            ps.Play();
            if (ambient)
            {
                emitter.transform.SetParent(transform,true);
                enabled = false;
            }
            else Destroy(emitter,1.5f);
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / (style == Style.CharmWave ? 1.1f : .72f));
            float radius = 1f - (1f-t)*(1f-t);
            transform.localScale = Vector3.Scale(scale,new Vector3(radius,Mathf.Sin(t*Mathf.PI),radius));
            transform.Rotate(0,Time.deltaTime*55,0);
            if (t>=1) Destroy(gameObject);
        }
    }
}

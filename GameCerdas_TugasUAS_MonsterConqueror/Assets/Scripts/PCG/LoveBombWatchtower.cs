using UnityEngine;

namespace MonsterConqueror.PCG
{
    public sealed class LoveBombWatchtower : MonoBehaviour
    {
        [SerializeField] private Renderer dome;
        [SerializeField] private Transform[] hearts;
        public float Height => dome.bounds.max.y - transform.position.y;

        // Local Y limits in Blender playback order (1, 2, 4, 3). One cycle is 72 frames at 24 fps.
        private static readonly Vector2[] Limits = {
            new(8.06f, 9.13f), new(8.65f, 9.48f), new(8.02f, 9.05f), new(8.12f, 8.99f)
        };

        private void Update() => Animate(Time.time);

        private void Animate(float seconds)
        {
            float phase = seconds * (2f * Mathf.PI / 3f);
            for (int i = 0; i < hearts.Length; i++)
            {
                Vector3 position = hearts[i].localPosition;
                float t = 0.5f + 0.5f * Mathf.Cos(phase - i * Mathf.PI / 2f);
                position.y = Mathf.Lerp(Limits[i].x, Limits[i].y, t);
                hearts[i].localPosition = position;
            }
        }
    }
}

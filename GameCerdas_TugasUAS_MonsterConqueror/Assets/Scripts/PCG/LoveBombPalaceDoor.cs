using UnityEngine;

namespace MonsterConqueror.PCG
{
    public sealed class LoveBombPalaceDoor : MonoBehaviour
    {
        public Transform left, right;
        private Transform player;
        private float angle;

        private void Update()
        {
            if (!player)
            {
                var actor = GameObject.FindGameObjectWithTag("Player");
                if (!actor) return;
                player = actor.transform;
            }
            Vector3 local = transform.InverseTransformPoint(player.position);
            bool nearby = Mathf.Abs(local.x)<2.1f && local.z>-2.2f && local.z<4.75f && Mathf.Abs(local.y)<3.4f;
            angle = Mathf.MoveTowards(angle, nearby ? 94f : 0f, 230f * Time.deltaTime);
            left.localRotation = Quaternion.Euler(0,angle,0);
            right.localRotation = Quaternion.Euler(0,-angle,0);
        }
    }
}

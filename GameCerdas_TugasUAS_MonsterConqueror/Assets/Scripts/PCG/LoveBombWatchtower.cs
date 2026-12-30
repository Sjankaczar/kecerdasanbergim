using UnityEngine;

namespace MonsterConqueror.PCG
{
    public sealed class LoveBombWatchtower : MonoBehaviour
    {
        [SerializeField] private Renderer dome;
        public float Height => dome.bounds.max.y - transform.position.y;
    }
}

using System.Collections;
using UnityEngine;

namespace MonsterConqueror.AI
{
    [DisallowMultipleComponent]
    public sealed class PlayerRespawnController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float respawnDelay = 1.5f;
        private CombatantHealth health;
        private SafeSpawnZone spawn;
        private CharacterController controller;
        private void Awake() { health = GetComponent<CombatantHealth>(); controller = GetComponent<CharacterController>(); }
        public void SetSpawn(SafeSpawnZone zone) { spawn = zone; }
        private void OnEnable() { if (health != null) health.Died += OnDied; }
        private void OnDisable() { if (health != null) health.Died -= OnDied; }
        private void OnDied(CombatantHealth _)
        {
            // Choose the checkpoint from the location where death happened. Do not
            // let vertical terrain height or movement during the respawn delay
            // select a checkpoint in a different biome.
            spawn = FindNearestSpawnZone(transform.position);
            StartCoroutine(Respawn());
        }

        private static SafeSpawnZone FindNearestSpawnZone(Vector3 position)
        {
            SafeSpawnZone nearestZone = null;
            float nearestDistance = float.MaxValue;
            Vector2 flatPosition = new Vector2(position.x, position.z);
            foreach (SafeSpawnZone zone in FindObjectsByType<SafeSpawnZone>())
            {
                Vector3 spawnPoint = zone.SpawnPoint;
                float distance = (new Vector2(spawnPoint.x, spawnPoint.z) - flatPosition).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestZone = zone;
                }
            }
            return nearestZone;
        }

        private IEnumerator Respawn()
        {
            if (controller != null) controller.enabled = false;
            yield return new WaitForSeconds(respawnDelay);
            if (spawn != null) transform.position = spawn.SpawnPoint;
            health.RestoreAfterRespawn();
            if (controller != null) controller.enabled = true;
        }
    }
}

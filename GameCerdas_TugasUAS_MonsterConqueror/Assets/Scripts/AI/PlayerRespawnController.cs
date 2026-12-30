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
        public System.Func<Vector3,int> AreaAt;
        public void PlaceAtCheckpoint()
        {
            if (!spawn || !controller) return;
            controller.enabled = false;
            transform.position = spawn.SpawnPoint + Vector3.up *
                ((controller.height * .5f - controller.center.y) * transform.lossyScale.y + .03f);
            controller.enabled = true;
        }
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

        private SafeSpawnZone FindNearestSpawnZone(Vector3 position)
        {
            SafeSpawnZone nearestZone = null;
            float nearestDistance = float.MaxValue;
            Vector2 flatPosition = new Vector2(position.x, position.z);
            foreach (SafeSpawnZone zone in FindObjectsByType<SafeSpawnZone>())
            {
                if (!GetComponent<DeveloperProgressState>().IsZoneUnlocked(zone.AreaId)) continue;
                if (AreaAt != null && zone.AreaId == AreaAt(position)) return zone;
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
            PlaceAtCheckpoint();
            GetComponent<PlayerRuntimeStats>().RestoreStamina();
            health.RestoreAfterRespawn();
            if (controller != null) controller.enabled = true;
        }
    }
}

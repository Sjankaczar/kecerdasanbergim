using System;
using UnityEngine;
using UnityEngine.AI;

namespace MonsterConqueror.AI
{
    public sealed class Companion : MonoBehaviour
    {
        public enum Order { Follow, Attack, Defend }
        [Serializable] class Policy { public int version; public int[] actions; }
        public Order Command;
        public CombatantHealth Health { get; private set; }
        public int Area { get; private set; }
        public string Action { get; private set; } = "Ready";
        Campaign campaign;
        NavMeshAgent agent;
        int[] actions;
        float decideAt, dodgeReady, evadeUntil, guardUntil, reviveAt;
        readonly Collider[] nearby = new Collider[96];

        // Keep a flank clear of the player, including when summoned beside a fence.
        static Vector3 FollowPoint(Transform player, Vector3 origin)
        {
            for (int i = 0; i < 8; i++)
            {
                var side = Quaternion.Euler(0, i * 45, 0) * player.right;
                var point = player.position + side * 1.9f;
                if (NavMesh.SamplePosition(point, out var hit, 1.1f, NavMesh.AllAreas) &&
                    Vector3.ProjectOnPlane(hit.position - player.position, Vector3.up).sqrMagnitude > 1.8f &&
                    !NavMesh.Raycast(origin, hit.position, out _, NavMesh.AllAreas) &&
                    !Physics.CheckCapsule(hit.position + Vector3.up * .45f, hit.position + Vector3.up * 1.2f,
                        .32f, ~0, QueryTriggerInteraction.Ignore))
                    return hit.position;
            }
            return origin;
        }

        public static Companion Spawn(Campaign owner, int area, GameObject prefab)
        {
            var player = owner.Progress.transform;
            if (!NavMesh.SamplePosition(player.position, out var hit, 3, NavMesh.AllAreas)) return null;
            var root = new GameObject("Companion - " + Campaign.Names[area]);
            root.transform.SetParent(owner.transform, false);
            root.transform.position = FollowPoint(player, hit.position);
            var ally = root.AddComponent<Companion>();
            ally.Area = area;
            ally.campaign = owner;
            ally.agent = root.AddComponent<NavMeshAgent>();
            ally.agent.radius = .32f;
            ally.agent.height = 1.5f;
            ally.agent.speed = 5;
            ally.agent.stoppingDistance = 1.1f;
            ally.Health = root.AddComponent<CombatantHealth>();
            ally.Health.Configure(150, 2);
            ally.Health.Died += _ => ally.reviveAt = Time.time + 15;
            var model = Instantiate(prefab, root.transform);
            foreach (var c in model.GetComponentsInChildren<Collider>()) c.enabled = false;
            var parts = model.GetComponentsInChildren<Renderer>();
            if (parts.Length > 0)
            {
                var bounds = parts[0].bounds;
                foreach (var part in parts) bounds.Encapsulate(part.bounds);
                float scale = 1.5f / Mathf.Max(.01f, bounds.size.y);
                model.transform.localScale *= scale;
                model.transform.position = root.transform.position + (model.transform.position -
                    new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)) * scale;
            }
            if (model.TryGetComponent<LoveBombMonsterGait>(out var gait)) gait.Configure(null, ally.agent);
            ally.LoadPolicy();
            return ally;
        }

        void LoadPolicy()
        {
            var asset = Resources.Load<TextAsset>("CompanionPolicy");
            try
            {
                var policy = asset ? JsonUtility.FromJson<Policy>(asset.text) : null;
                if (policy != null && policy.version == 1 && policy.actions?.Length == 8 &&
                    Array.TrueForAll(policy.actions, a => a >= 0 && a <= 2)) actions = policy.actions;
            }
            catch (ArgumentException) { }
            if (actions == null) Debug.LogWarning("Companion policy unavailable. Using defensive fallback.");
        }

        public int Mitigate(int damage) => Time.time < evadeUntil ? 0 :
            Time.time < guardUntil ? Mathf.RoundToInt(damage * .35f) : damage;

        void Update()
        {
            if (Time.timeScale == 0 || !agent.isOnNavMesh || !campaign.Progress) return;
            var player = campaign.Progress.transform;
            if (Health.IsDead)
            {
                agent.isStopped = true;
                Action = "Recovering";
                if (Time.time < reviveAt) return;
                Health.RestoreAfterRespawn();
                agent.isStopped = false;
                if (NavMesh.SamplePosition(player.position, out var spot, 3, NavMesh.AllAreas)) agent.Warp(FollowPoint(player, spot.position));
            }
            if (Time.time < decideAt || Time.time < evadeUntil) return;
            decideAt = Time.time + .15f;
            float leash = Command == Order.Attack ? 14 : Command == Order.Defend ? 6 : 2.5f;
            int count = Physics.OverlapSphereNonAlloc(player.position, leash, nearby, ~0, QueryTriggerInteraction.Ignore);
            EnemyCombatAI foe = null;
            float best = float.PositiveInfinity;
            bool danger = false;
            var preferred = player.GetComponent<PlayerActionController>().CurrentTarget;
            for (int i=0; i<count; i++)
            {
                var enemy = nearby[i].GetComponentInParent<EnemyCombatAI>();
                if (!enemy || enemy.GetComponent<CombatantHealth>().IsDead) continue;
                danger |= enemy.Threatens(transform.position);
                float distance = Vector3.Distance(enemy.transform.position,
                    Command == Order.Defend ? player.position : transform.position);
                if (Command == Order.Attack && preferred && enemy.gameObject == preferred.gameObject) distance = 0;
                if (distance >= best) continue;
                best = distance;
                foe = enemy;
            }
            if (!foe || campaign.Progress.Completed || player.GetComponent<CombatantHealth>().IsDead)
            {
                Action = "Following";
                agent.stoppingDistance = .3f;
                if (NavMesh.SamplePosition(player.position, out var origin, 3, NavMesh.AllAreas))
                    agent.SetDestination(FollowPoint(player, origin.position));
                Health.Heal(1);
                return;
            }
            Vector3 delta = foe.transform.position - transform.position;
            agent.stoppingDistance = 1.1f;
            agent.SetDestination(foe.transform.position);
            if (!danger && delta.magnitude > 2.3f) { Action = "Closing in"; return; }
            int state = (Health.CurrentHealth <= 50 ? 4 : 0) + (danger ? 2 : 0) + (Time.time < dodgeReady ? 1 : 0);
            int choice = actions != null ? actions[state] : danger ? 1 : 0;
            decideAt = Time.time + .6f;
            if (choice == 2 && Time.time >= dodgeReady)
            {
                Action = "Dodge";
                dodgeReady = Time.time + 2.4f;
                evadeUntil = decideAt;
                agent.SetDestination(transform.position - delta.normalized * 3);
                return;
            }
            bool parry = choice != 0;
            Action = parry ? "Parry" : "Attack";
            if (parry) guardUntil = decideAt;
            if (delta.magnitude > 2.3f || agent.Raycast(foe.transform.position, out _)) return;
            GetComponentInChildren<LoveBombMonsterGait>()?.Strike();
            GameSounds.Play(Cue.Attack);
            foe.GetComponent<CombatantHealth>().TakeDamage(parry ? 14 : 22);
        }
    }
}

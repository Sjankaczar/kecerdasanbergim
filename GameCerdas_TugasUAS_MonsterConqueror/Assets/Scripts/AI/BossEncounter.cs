using UnityEngine;
using UnityEngine.AI;

namespace MonsterConqueror.AI
{
    public sealed class BossEncounter : MonoBehaviour, IPlayerInteractable
    {
        public enum Phase { Hunting, Telegraph, Recovery, Defeated }
        public Phase State { get; private set; }
        public bool Defeated => State == Phase.Defeated;
        public string InteractionPrompt => Defeated ? "[E] Recruit " + Campaign.Names[area] : null;
        Campaign campaign;
        int area, pattern;
        float until, radius;
        Vector3 center;
        LineRenderer ring;
        NavMeshAgent agent;
        EnemyCombatAI combat;
        bool heavy;

        public void Init(Campaign owner, int id)
        {
            campaign = owner;
            area = id;
            combat = GetComponent<EnemyCombatAI>();
            agent = GetComponent<NavMeshAgent>();
            ring = new GameObject("Impact warning").AddComponent<LineRenderer>();
            ring.transform.SetParent(transform, false);
            ring.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            ring.loop = true;
            ring.positionCount = 64;
            ring.enabled = false;
        }

        public void Interact(GameObject player)
        {
            if (Defeated && player == campaign.Progress.gameObject) campaign.Recruit(area);
        }

        public void Defeat()
        {
            State = Phase.Defeated;
            ring.enabled = false;
            var trigger = GetComponent<CapsuleCollider>();
            trigger.isTrigger = true;
            trigger.enabled = true;
            transform.localScale *= .7f;
            campaign.Defeat(area);
        }

        /// <summary>
        /// Memulihkan boss yang sudah pernah dikalahkan di sesi ini ke kondisi defeated,
        /// tanpa memicu reward/unlock ulang. Dipakai saat dunia di-generate ulang agar
        /// boss tersebut tidak muncul lagi sebagai boss yang harus dilawan.
        /// </summary>
        public void RestoreDefeatedState()
        {
            if (Defeated) return;
            State = Phase.Defeated;
            if (ring != null) ring.enabled = false;

            var health = GetComponent<CombatantHealth>();
            if (health != null) health.MarkDefeated();

            if (agent != null)
            {
                if (agent.isOnNavMesh) agent.isStopped = true;
                agent.enabled = false;
            }

            var fsm = GetComponent<ForestEnemyFSM>();
            if (fsm != null) fsm.enabled = false;

            var trigger = GetComponent<CapsuleCollider>();
            if (trigger != null)
            {
                trigger.isTrigger = true;
                trigger.enabled = true;
            }

            transform.localScale *= .7f;
        }

        public bool Threatens(Vector3 position) =>
            State == Phase.Telegraph && until - Time.time <= .6f && Inside(position);

        bool Inside(Vector3 point) => Mathf.Abs(point.y - center.y) < 2 &&
            Vector3.ProjectOnPlane(point - center, Vector3.up).sqrMagnitude <= radius * radius;

        void Hit(CombatantHealth victim)
        {
            if (!victim || victim.IsDead || !Inside(victim.transform.position)
                || SafeSpawnZone.IsProtected(victim.transform.position)) return;
            victim.TakeDamage(combat.AttackDamage + (heavy ? 10 : 0));
        }

        void Update()
        {
            if (Defeated || !campaign.Progress || Time.timeScale == 0) return;
            if (State == Phase.Telegraph)
            {
                ring.widthMultiplier = .08f + .14f * Mathf.PingPong(Time.time * 4, 1);
                if (Time.time < until) return;
                ring.enabled = false;
                if (area != 2) combat.Strike();
                Hit(campaign.Progress.GetComponent<CombatantHealth>());
                if (campaign.Ally) Hit(campaign.Ally.Health);
                State = Phase.Recovery;
                until = Time.time + (heavy ? 1.5f : .85f);
                return;
            }
            if (Time.time < until || !agent.isOnNavMesh) return;
            State = Phase.Hunting;
            agent.isStopped = false;
            Transform target = combat.Victim;
            if (!target || SafeSpawnZone.IsProtected(target.position) ||
                Vector3.Distance(transform.position, target.position) > (area == 1 ? 3 : 5)) return;
            heavy = ++pattern % (area == 2 ? 2 : 3) == 0;
            radius = heavy ? 3.8f : 1.6f;
            center = heavy || area == 1 ? transform.position : target.position;
            if (area == 1 && !heavy) center = Vector3.Lerp(center, target.position, .75f);
            agent.isStopped = true;
            State = Phase.Telegraph;
            until = Time.time + (heavy ? 1.45f : .85f);
            if (area == 2) combat.Strike(until - Time.time);
            else GetComponentInChildren<LoveBombMonsterGait>()?.PreparePunch(until - Time.time, heavy);
            ring.startColor = ring.endColor = heavy ? Color.red : new Color(1,.6f,.1f);
            for (int i=0; i<ring.positionCount; i++)
            {
                Vector3 p = center + Quaternion.Euler(0,i*360f/ring.positionCount,0) * Vector3.forward * radius;
                if (NavMesh.SamplePosition(p, out var hit, 2, NavMesh.AllAreas)) p.y = hit.position.y;
                ring.SetPosition(i, p + Vector3.up * .12f);
            }
            ring.enabled = true;
        }

        void OnDestroy() { if (ring) Destroy(ring.sharedMaterial); }
    }
}

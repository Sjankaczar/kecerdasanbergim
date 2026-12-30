using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MonsterConqueror.UI;

namespace MonsterConqueror.AI
{
    public sealed class Campaign : MonoBehaviour
    {
        public static readonly string[] Names = { "Love Bomb Queen", "Goblin Boss", "Fungi Boss" };
        [Header("Material drop chances per defeated enemy")]
        [SerializeField, Range(0f, 1f)] private float boneDropChance = .70f;
        [SerializeField, Range(0f, 1f)] private float meatDropChance = .45f;
        [SerializeField, Range(0f, 1f)] private float hideDropChance = .25f;
        public Func<Vector3,int> AreaAt;
        public DeveloperProgressState Progress { get; private set; }
        public Companion Ally { get; private set; }
        public readonly BossEncounter[] Bosses = new BossEncounter[3];
        readonly GameObject[] models = new GameObject[3];
        readonly Dictionary<Transform, List<Action>> packs = new Dictionary<Transform, List<Action>>();
        Transform world;
        public string Notice { get; private set; }
        public float NoticeUntil { get; private set; }
        private ItemNotificationUI itemNotifications;
        private CombatantHealth playerHealth;

        public void Begin(GameObject player, Transform parent)
        {
            Progress = player.GetComponent<DeveloperProgressState>();
            Progress.ResetWorld();
            if (playerHealth != null) playerHealth.Died -= OnPlayerDied;
            playerHealth = player.GetComponent<CombatantHealth>();
            if (playerHealth != null) playerHealth.Died += OnPlayerDied;
            playerController = player.GetComponent<CharacterController>();
            lastAllowedPosition = player.transform.position;
            world = parent;
            if (!player.GetComponent<GameSounds>()) player.AddComponent<GameSounds>();
            gameObject.AddComponent<CampaignPanel>();
            itemNotifications = GetComponent<ItemNotificationUI>();
            if (!itemNotifications) itemNotifications = gameObject.AddComponent<ItemNotificationUI>();
            Refresh();
        }

        private CharacterController playerController;
        private Vector3 lastAllowedPosition;

        private void OnDestroy()
        {
            if (playerHealth != null) playerHealth.Died -= OnPlayerDied;
        }

        private void OnPlayerDied(CombatantHealth _)
        {
            if (Progress && AreaAt != null) Progress.RecordCombatResult(AreaAt(playerHealth.transform.position), true);
        }

        private void RecordNearbyWin(int area, Vector3 enemyPosition)
        {
            if (!Progress || !playerHealth || playerHealth.IsDead || AreaAt == null) return;
            if (AreaAt(playerHealth.transform.position) != area) return;
            if ((playerHealth.transform.position - enemyPosition).sqrMagnitude > 14f * 14f) return;
            Progress.RecordCombatResult(area, false, (float)playerHealth.CurrentHealth / playerHealth.MaxHealth);
        }

        // Check the final position after both normal movement and dodge.
        private void LateUpdate()
        {
            if (!playerController || !playerController.enabled || AreaAt == null) return;
            var player = playerController.transform;
            if (Progress.IsZoneUnlocked(AreaAt(player.position)))
            {
                lastAllowedPosition = player.position;
                return;
            }

            playerController.enabled = false;
            player.position = lastAllowedPosition;
            playerController.enabled = true;
        }

        public void RegisterBoss(int area, EnemyCombatAI enemy, GameObject model)
        {
            models[area] = model;
            Bosses[area] = enemy.gameObject.AddComponent<BossEncounter>();
            Bosses[area].Init(this, area);
            var health = enemy.GetComponent<CombatantHealth>();
            if (health != null) health.Died += _ =>
            {
                RollMaterialDrops();
                RecordNearbyWin(area, enemy.transform.position);
            };
        }

        public void RegisterMember(Transform group, int area, EnemyCombatAI enemy, Action recreate)
        {
            if (!packs.TryGetValue(group, out var members))
                packs.Add(group, members = new List<Action>());
            members.Add(recreate);
            enemy.GetComponent<CombatantHealth>().Died += _ =>
            {
                if (!Progress || Progress.Completed) return;
                RollMaterialDrops();
                RecordNearbyWin(area, enemy.transform.position);
                MeatPickup.Spawn(transform, enemy.transform.position);
                if (members.Count == 0) return;
                foreach (var other in group.GetComponentsInChildren<EnemyCombatAI>(true))
                    if (!other.GetComponent<BossEncounter>() && !other.GetComponent<CombatantHealth>().IsDead) return;
                StartCoroutine(Respawn(group, members));
            };
            // Keep regular enemies present in every biome from the start. Zone unlocks
            // continue to control access through gates and boss encounters.
            if (Progress) enemy.gameObject.SetActive(!Progress.Completed);
        }

        private void RollMaterialDrops()
        {
            if (!Progress || Progress.Completed) return;

            int bones = UnityEngine.Random.value < boneDropChance ? 1 : 0;
            int meat = UnityEngine.Random.value < meatDropChance ? 1 : 0;
            int hide = UnityEngine.Random.value < hideDropChance ? 1 : 0;
            if (bones + meat + hide == 0) return;

            Progress.AddBoneMaterials(bones);
            Progress.AddMeatMaterials(meat);
            Progress.AddHideMaterials(hide);
            GameSounds.Play(Cue.Pickup);
            if (itemNotifications)
            {
                if (bones > 0) itemNotifications.Show("BONE MATERIAL", bones);
                if (meat > 0) itemNotifications.Show("MEAT", meat);
                if (hide > 0) itemNotifications.Show("HIDE", hide);
            }
        }

        IEnumerator Respawn(Transform group, List<Action> members)
        {
            yield return new WaitForSeconds(10);
            if (Progress.Completed || !group) yield break;
            packs.Remove(group);
            foreach (var create in members) create();
        }

        public void Defeat(int area)
        {
            Progress.SetBossDefeated(area, true);
            // Urutan progresi: Goblin -> Love Bomb -> Fungi.
            // Goblin Boss kalah: barrier Goblin <-> Love Bomb hilang (area Love Bomb terbuka).
            // Love Bomb Queen kalah: area Fungi terbuka sehingga semua barrier hilang.
            if (area == DeveloperProgressState.StartArea)
            {
                Progress.SetZoneUnlocked(DeveloperProgressState.SecondArea, true);
                Notify("Love Bomb area unlocked");
            }
            else if (area == DeveloperProgressState.SecondArea)
            {
                Progress.SetZoneUnlocked(DeveloperProgressState.FinalArea, true);
                Notify("Fungi area unlocked");
            }
            Refresh();
        }

        public void Recruit(int area)
        {
            if (Progress.Completed || !Bosses[area].Defeated || Progress.IsBossRecruited(area)) return;
            Progress.SetBossRecruited(area, true);
            Progress.SetBossInRoster(area, true);
            GameSounds.Play(Cue.Recruit);
            Notify(Names[area] + " joined your roster");
            if (area == 2) Progress.Complete();
            Refresh();
            if (!Ally) Select(area);
        }

        public void Notify(string message)
        {
            Notice = message;
            NoticeUntil = Time.time + 4;
        }

        public void Select(int area)
        {
            if (Ally && Ally.Area == area) return;
            if (area >= 0 && (!Progress.IsBossInRoster(area) || !models[area])) return;
            if (Ally)
            {
                Ally.gameObject.SetActive(false);
                Destroy(Ally.gameObject);
                Ally = null;
            }
            if (area >= 0) Ally = Companion.Spawn(this, area, models[area]);
        }

        public void Refresh()
        {
            // Barrier hanya aktif di perbatasan yang salah satu sisinya masih terkunci.
            // Begitu kedua area terbuka, dinding hologram (beserta collider-nya) hilang.
            for (int a = 0; a < 2; a++)
                for (int b = a + 1; b < 3; b++)
                {
                    var gate = world.Find($"Gate_{a}_{b}");
                    if (gate) gate.gameObject.SetActive(!Progress.IsZoneUnlocked(a) || !Progress.IsZoneUnlocked(b));
                }
            foreach (var enemy in GetComponentsInChildren<EnemyCombatAI>(true))
            {
                var boss = enemy.GetComponent<BossEncounter>();
                bool zoneAvailable = Progress.IsZoneUnlocked(enemy.Area);
                bool active = !Progress.Completed && (!boss ||
                    (zoneAvailable && !Progress.IsBossRecruited(enemy.Area)));
                enemy.gameObject.SetActive(active);
            }
            if (Ally && !Progress.IsBossInRoster(Ally.Area)) Select(-1);
        }
    }
}

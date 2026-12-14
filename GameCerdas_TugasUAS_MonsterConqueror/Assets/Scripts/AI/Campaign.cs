using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterConqueror.AI
{
    public sealed class Campaign : MonoBehaviour
    {
        public static readonly string[] Names = { "Love Bomb Queen", "Goblin Boss", "Fungi Boss" };
        public Func<Vector3,int> AreaAt;
        public DeveloperProgressState Progress { get; private set; }
        public Companion Ally { get; private set; }
        public readonly BossEncounter[] Bosses = new BossEncounter[3];
        readonly GameObject[] models = new GameObject[3];
        readonly Dictionary<Transform, List<Action>> packs = new Dictionary<Transform, List<Action>>();
        Transform world;
        public string Notice { get; private set; }
        public float NoticeUntil { get; private set; }

        public void Begin(GameObject player, Transform parent)
        {
            Progress = player.GetComponent<DeveloperProgressState>();
            Progress.ResetWorld();
            world = parent;
            if (!player.GetComponent<GameSounds>()) player.AddComponent<GameSounds>();
            gameObject.AddComponent<CampaignPanel>();
            Refresh();
        }

        public void RegisterBoss(int area, EnemyCombatAI enemy, GameObject model)
        {
            models[area] = model;
            Bosses[area] = enemy.gameObject.AddComponent<BossEncounter>();
            Bosses[area].Init(this, area);
        }

        public void RegisterMember(Transform group, int area, EnemyCombatAI enemy, Action recreate)
        {
            if (!packs.TryGetValue(group, out var members))
                packs.Add(group, members = new List<Action>());
            members.Add(recreate);
            enemy.GetComponent<CombatantHealth>().Died += _ =>
            {
                if (!Progress || Progress.Completed) return;
                Progress.AdjustThreat(area, 1);
                Progress.AddMaterials(1);
                MeatPickup.Spawn(transform, enemy.transform.position);
                GameSounds.Play(Cue.Pickup);
                if (members.Count == 0) return;
                foreach (var other in group.GetComponentsInChildren<EnemyCombatAI>(true))
                    if (!other.GetComponent<BossEncounter>() && !other.GetComponent<CombatantHealth>().IsDead) return;
                StartCoroutine(Respawn(group, members));
            };
            if (Progress) enemy.gameObject.SetActive(Progress.IsZoneUnlocked(area));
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
            Progress.AdjustThreat(area, 5);
            if (area < 2)
            {
                Progress.SetZoneUnlocked(area + 1, true);
                Progress.AdjustThreat(area + 1, 5);
                Notify(area == 0 ? "Goblin unlocked" : "Fungi unlocked");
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
            for (int a = 0; a < 2; a++)
                for (int b = a + 1; b < 3; b++)
                {
                    var gate = world.Find($"Gate_{a}_{b}");
                    if (gate) gate.gameObject.SetActive(!Progress.IsZoneUnlocked(a) || !Progress.IsZoneUnlocked(b));
                }
            foreach (var enemy in GetComponentsInChildren<EnemyCombatAI>(true))
            {
                var boss = enemy.GetComponent<BossEncounter>();
                bool active = !Progress.Completed && Progress.IsZoneUnlocked(enemy.Area)
                    && (!boss || !Progress.IsBossRecruited(enemy.Area));
                enemy.gameObject.SetActive(active);
            }
            if (Ally && !Progress.IsBossInRoster(Ally.Area)) Select(-1);
        }
    }
}

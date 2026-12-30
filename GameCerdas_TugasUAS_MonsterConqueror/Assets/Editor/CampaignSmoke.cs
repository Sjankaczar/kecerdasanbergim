using System;
using System.Linq;
using MonsterConqueror.AI;
using MonsterConqueror.PCG;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Batch entry point. Exercise the generated scene without writing achievements.
[InitializeOnLoad]
public static class CampaignSmoke
{
    const string Key = "CampaignSmoke.Running";
    static int phase, seed;
    static float next;
    static Transform group;
    static int size;
    static double deadline;
    static CampaignSmoke()
    {
        if (Application.isBatchMode && SessionState.GetBool(Key,false)) Watch();
    }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch mode only");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool(Key,true);
        Watch();
        EditorApplication.EnterPlaymode();
    }
    public static void TestCurrentRun()
    {
        if (!EditorApplication.isPlaying || Application.isBatchMode) throw new InvalidOperationException();
        phase = seed = 0;
        next = 0;
        Watch();
    }
    static void Watch()
    {
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }
    static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }
    static void Tick()
    {
        try
        {
            Check(EditorApplication.timeSinceStartup < deadline, "Timeout");
            if (!EditorApplication.isPlaying && !Application.isBatchMode)
            {
                EditorApplication.update -= Tick;
                return;
            }
            if (!EditorApplication.isPlaying || Time.time < next) return;
            var game = Object.FindAnyObjectByType<Campaign>();
            if (!game || !game.Progress) return;
            var player = game.Progress;
            var health = player.GetComponent<CombatantHealth>();
            var zones = Object.FindObjectsByType<SafeSpawnZone>();
            switch (phase)
            {
                case 0:
                    Check(zones.Length == 3 && zones.All(z => game.AreaAt(z.SpawnPoint) == z.AreaId)
                        && zones.Select(z => z.AreaId).Distinct().Count() == 3, "Checkpoints");
                    Check(game.Bosses.All(b => b), "Missing boss");
                    Check(game.AreaAt(player.transform.position) == 0, "Start biome");
                    Debug.Log("SMOKE zones and bosses OK " + seed);
                    if (++seed < 3)
                    {
                        var config = Resources.FindObjectsOfTypeAll<WorldConfig>().First(c => c.name == "Default_Runtime_WorldConfig");
                        config.seed++;
                        Object.FindAnyObjectByType<WorldGenerator>().GenerateWorld();
                        next = Time.time + .2f;
                        return;
                    }
                    health.TakeDamage(2000000);
                    next = Time.time + 1.8f;
                    break;
                case 1:
                    Check(!health.IsDead && health.CurrentHealth == health.MaxHealth && zones.Any(z => z.Contains(player.transform.position)), "Respawn");
                    game.Bosses[0].GetComponent<CombatantHealth>().TakeDamage(2000000);
                    next = Time.time + .3f;
                    break;
                case 2:
                    Check(game.Bosses[0].Defeated && player.IsZoneUnlocked(1) && !player.IsZoneUnlocked(2), "First unlock");
                    game.Recruit(0);
                    Check(game.Ally && player.IsBossInRoster(0), "Companion");
                    game.Bosses[1].GetComponent<CombatantHealth>().TakeDamage(2000000);
                    next = Time.time + .3f;
                    break;
                case 3:
                    Check(player.IsZoneUnlocked(2), "Fungi unlock");
                    group = game.GetComponentsInChildren<EnemyCombatAI>().First(e => e.Area == 1 && !e.GetComponent<BossEncounter>()).transform.parent;
                    var pack = group.GetComponentsInChildren<EnemyCombatAI>();
                    size = pack.Length;
                    foreach (var enemy in pack) enemy.GetComponent<CombatantHealth>().TakeDamage(2000000);
                    next = Time.time + 9;
                    break;
                case 4:
                    Check(group.GetComponentsInChildren<EnemyCombatAI>().Length == 0, "Pack respawned early");
                    next = Time.time + 1.5f;
                    break;
                case 5:
                    var restored = group.GetComponentsInChildren<EnemyCombatAI>();
                    Check(restored.Length == size && restored.All(e => e.Level >= 2 && e.Level <= 10), "Pack respawn or threat");
                    Debug.Log("SMOKE PASS");
                    SessionState.SetBool(Key,false);
                    EditorApplication.update -= Tick;
                    if (Application.isBatchMode) EditorApplication.Exit(0);
                    return;
            }
            phase++;
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorApplication.update -= Tick;
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}

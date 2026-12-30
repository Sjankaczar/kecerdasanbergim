using System;
using System.Collections;
using System.Linq;
using MonsterConqueror.AI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

// Run manually from Play Mode. This test unlocks the local achievement.
public static class CampaignFinaleTest
{
    public static void Run()
    {
        var game = Object.FindAnyObjectByType<Campaign>();
        if (!Application.isPlaying || !game || !game.Progress || game.Progress.IsZoneUnlocked(1))
            throw new InvalidOperationException("Start a fresh SampleScene in Play Mode first");
        game.StartCoroutine(Play(game));
    }

    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("FINALE " + message);
    }

    static IEnumerator Press(Keyboard keyboard, Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return new WaitForSeconds(.65f);
    }

    static IEnumerator Play(Campaign game)
    {
        var player = game.Progress;
        var controller = player.GetComponent<CharacterController>();
        var stats = player.GetComponent<PlayerRuntimeStats>();
        stats.SetAttributes(1000, 80, 10, 5, 1, 1000);
        stats.RestoreStamina();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        Transform pending = null;
        try
        {
            for (int i = 0; i < 3; i++)
            {
                var boss = game.Bosses[i];
                Require(player.IsZoneUnlocked(i) && boss.isActiveAndEnabled, "Locked boss " + i);
                for (int turn = 0; turn < 12 && !boss.Defeated; turn++)
                {
                    if (turn == 0 || Vector3.Distance(controller.transform.position, boss.transform.position) > 2.3f)
                    {
                        controller.enabled = false;
                        controller.transform.position = boss.transform.position + Vector3.up * .65f + Vector3.back * 1.6f;
                        controller.enabled = true;
                        yield return new WaitForSeconds(.25f);
                    }
                    player.transform.forward = Vector3.ProjectOnPlane(boss.transform.position-player.transform.position, Vector3.up);
                    yield return Press(keyboard, Key.K);
                }
                Require(boss.Defeated, "Combat failed " + i + " HP " + boss.GetComponent<CombatantHealth>().CurrentHealth);
                var target = player.GetComponent<PlayerInteractionController>().CurrentTarget;
                Require(ReferenceEquals(target, boss), "Missing recruit prompt " + i);
                Debug.Log("FINALE " + target.InteractionPrompt);
                Require(!player.Completed, "Premature completion");
                if (i == 2)
                {
                    // Start an actual respawn countdown just before the final interaction.
                    pending = game.GetComponentsInChildren<EnemyCombatAI>()
                        .First(e => e.Area == 1 && !e.GetComponent<BossEncounter>()).transform.parent;
                    foreach (var member in pending.GetComponentsInChildren<EnemyCombatAI>())
                        member.GetComponent<CombatantHealth>().TakeDamage(2000000);
                }
                yield return Press(keyboard, Key.E);
                Require(player.IsBossInRoster(i) && player.IsBossRecruited(i) && !boss.gameObject.activeSelf, "Recruit failed " + i);
                Debug.Log("FINALE recruited " + Campaign.Names[i]);
            }
            Require(player.Completed && PlayerPrefs.GetInt("MonsterConqueror.Hidden.Fungi") == 1, "Missing achievement");
            game.Select(2);
            Require(game.Ally && game.Ally.Area == 2, "Cannot summon Fungi");
            yield return new WaitForSeconds(1);
            Require(Vector3.ProjectOnPlane(game.Ally.transform.position - player.transform.position, Vector3.up)
                .magnitude > 1, "Companion overlaps player");
            ScreenCapture.CaptureScreenshot("Logs/FungiFinale.png");
            var xp = player.GetComponent<PlayerExperience>();
            int level = xp.Level, points = xp.CurrentExperience, materials = player.MonsterMaterials;
            yield return new WaitForSeconds(11);
            Require(pending && pending.GetComponentsInChildren<EnemyCombatAI>(true).Length == 0, "Pending wave respawned");
            Require(!game.GetComponentsInChildren<EnemyCombatAI>().Any(), "Encounter resumed");
            Require(level == xp.Level && points == xp.CurrentExperience && materials == player.MonsterMaterials, "Progress changed");
            Debug.Log("FINALE PASS / achievement saved, roster 3, no active encounters after 11s");
        }
        finally
        {
            if (keyboard.added) InputSystem.RemoveDevice(keyboard);
        }
    }
}

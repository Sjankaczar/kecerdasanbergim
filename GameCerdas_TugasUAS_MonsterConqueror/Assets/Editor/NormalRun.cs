using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MonsterConqueror.AI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Editor-only pilot. Reads world positions to plan routes and sends keyboard input only.
public static class NormalRun
{
    public static bool Running { get; private set; }
    public static Vector3 Waypoint;
    public static void Run()
    {
        var game = Object.FindAnyObjectByType<Campaign>();
        if (!Application.isPlaying || !game || Running) return;
        game.StartCoroutine(Play(game));
    }

    static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
    static Vector3 Steering(Vector3 from, Vector3 to)
    {
        var path = new NavMeshPath();
        if (Flat(to-from).magnitude > 3 &&
            NavMesh.SamplePosition(from, out var a, 2, -1) &&
            NavMesh.SamplePosition(to, out var b, 2, -1) &&
            NavMesh.CalculatePath(a.position,b.position,-1,path))
        {
            foreach (var point in path.corners)
                if (Flat(point-from).magnitude > .65f) return point;
        }
        return to;
    }

    static IEnumerator Play(Campaign game)
    {
        var p = game.Progress;
        var health = p.GetComponent<CombatantHealth>();
        var stats = p.GetComponent<PlayerRuntimeStats>();
        var xp = p.GetComponent<PlayerExperience>();
        var interaction = p.GetComponent<PlayerInteractionController>();
        if (xp.Level != 1 || stats.MaxHp != 100 || stats.Attack != 12 || stats.Defense != 2 ||
            stats.MaxStamina != 100 || p.IsZoneUnlocked(1)) throw new System.InvalidOperationException("Fresh run required");
        var kb = InputSystem.AddDevice<Keyboard>();
        Running = true;
        float start=Time.time, nextLog=0, attack=0, sample=0, jump=0, distance=0, plan=0;
        int area=0, deaths=0, damage=0, lastHp=health.CurrentHealth, stuck=0;
        Vector3 previous=p.transform.position, anchor=previous;
        bool evading=false, dead=false, rest=false;
        var keys = new List<Key>();
        try
        {
            while (Time.time-start < 420 && area < 3)
            {
                var pos=p.transform.position;
                if (!dead && !health.IsDead) distance+=Flat(pos-previous).magnitude;
                previous=pos;
                damage+=Mathf.Max(0,lastHp-health.CurrentHealth);
                lastHp=health.CurrentHealth;
                if (!dead && health.IsDead) { deaths++; nextLog=0; }
                dead=health.IsDead;
                var boss=game.Bosses[area];
                var dest=boss.transform.position;
                float range=Flat(dest-pos).magnitude;
                if (Time.time >= nextLog || p.IsBossRecruited(area))
                {
                    Debug.Log($"NORMAL {Time.time-start:F1}s {distance:F0}m area={area} lv={xp.Level} hp={lastHp}/{health.MaxHealth} damage={damage} deaths={deaths} stamina={stats.Stamina:F0} boss={boss.GetComponent<CombatantHealth>().CurrentHealth} range={range:F1} player={pos:F1} goal={dest:F1} via={Waypoint:F1} stuck={stuck} recruited={p.IsBossRecruited(area)}");
                    nextLog=Time.time+5;
                }
                keys.Clear();
                if (p.IsBossRecruited(area)) { area++; plan=sample=0; nextLog=0; }
                else if (!dead)
                {
                    if (boss.Defeated && ReferenceEquals(interaction.CurrentTarget,boss)) keys.Add(Key.E);
                    else
                    {
                        if (Time.time>=sample)
                        {
                            stuck=Flat(pos-anchor).magnitude<.45f && range>2.4f ? stuck+1 : 0;
                            sample=Time.time+.65f;
                            anchor=pos;
                        }
                        if (Time.time>=plan || Flat(Waypoint-pos).magnitude<.65f)
                        {
                            Waypoint=Steering(pos,dest);
                            plan=Time.time+.35f;
                        }
                        Vector3 move=Flat(Waypoint-pos);
                        if (range<3.2f) move=Flat(dest-pos);
                        if (boss.State != BossEncounter.Phase.Telegraph) evading=false;
                        if (boss.Threatens(pos)) evading=true;
                        if (evading) move=boss.Threatens(pos) ? -Flat(dest-pos) : Vector3.zero;
                        else if (range<1.55f && Vector3.Dot(p.transform.forward,move.normalized)>.25f) move=Vector3.zero;
                        if (stuck>=2 && Time.time>jump) { keys.Add(Key.Space); jump=Time.time+1.6f; }
                        if (stuck>=4) move=Quaternion.Euler(0, (stuck%6<3?1:-1)*80,0)*move;
                        var forward=Flat(Camera.main.transform.forward).normalized;
                        float x=Vector3.Dot(Vector3.Cross(Vector3.up,forward),move.normalized);
                        float z=Vector3.Dot(forward,move.normalized);
                        if (Mathf.Abs(x)>.38f) keys.Add(x>0?Key.D:Key.A);
                        if (Mathf.Abs(z)>.38f) keys.Add(z>0?Key.W:Key.S);
                        if (stats.Stamina<10) rest=true;
                        if (stats.Stamina>65) rest=false;
                        if (!evading && !rest && !boss.Defeated && range<2.1f && Time.time>attack)
                        {
                            keys.Add(Key.J);
                            attack=Time.time+.59f;
                        }
                    }
                }
                InputSystem.QueueStateEvent(kb,new KeyboardState(keys.ToArray()));
                yield return null;
            }
            Debug.Log($"NORMAL end completed={p.Completed} roster={area} time={Time.time-start:F1} deaths={deaths} damage={damage} distance={distance:F1}");
        }
        finally
        {
            if (kb.added) InputSystem.RemoveDevice(kb);
            Running=false;
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MonsterConqueror.AI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Editor-only keyboard playtest. No boss registry, attack phases, impact times or Threatens().
public sealed class ExplorationRun
{
    readonly System.Random random;
    readonly Campaign game;
    readonly Transform player;
    readonly List<Vector3> visited = new List<Vector3>();
    Vector3 lastSeen, goal, via, anchor, retreat;
    float seenAt=-100, firstSeen=-1, reactAt, retreatEnd, nextAttack, nextReport, nextStep, nextJump;
    float start, areaStart, distance;
    bool warning, rest, hasGoal;
    int area, noticed, missed, deaths, damage, stuck, stops;
    public static bool Active { get; private set; }

    public static void Run(int seed)
    {
        var campaign = Object.FindAnyObjectByType<Campaign>();
        if (Active || !Application.isPlaying || !campaign || !campaign.Progress) return;
        campaign.StartCoroutine(new ExplorationRun(campaign, seed).Play());
    }

    ExplorationRun(Campaign campaign, int seed)
    {
        random = new System.Random(seed);
        game = campaign;
        player = game.Progress.transform;
    }
    float Roll(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
    static Vector3 Flat(Vector3 delta) => Vector3.ProjectOnPlane(delta,Vector3.up);
    static float Gap(Vector3 a,Vector3 b) => Flat(a-b).magnitude;

    // Sample the minimap every 6 m. Try busy road junctions first, then sweep unvisited ground.
    bool PickLandmark()
    {
        var map = GameObject.Find("TerrainMap").GetComponent<UnityEngine.UI.RawImage>().texture as Texture2D;
        var ground = GameObject.Find("Procedural_Terrain").GetComponent<Collider>();
        var bounds = ground.bounds;
        float best=float.NegativeInfinity;
        var pos=player.position;
        bool found=false;
        for (float x=8;x<bounds.max.x-4;x+=6)
        for (float z=8;z<bounds.max.z-4;z+=6)
        {
            var point=new Vector3(x,0,z);
            if (game.AreaAt(point)!=area || visited.Any(v=>Gap(v,point)<17)) continue;
            int road=0;
            for (int i=-6;i<=6;i+=2)
            for (int j=-6;j<=6;j+=2)
            {
                Color c=map.GetPixelBilinear((x+i)/bounds.size.x,(z+j)/bounds.size.z);
                if (c.r>c.g*1.25f && c.g>c.b*1.35f && c.g>.22f) road++;
            }
            float score=road*(stops<3 ? 4 : .3f) - Gap(pos,point)*.42f + Roll(-3,3);
            if (score<=best || !ground.Raycast(new Ray(point+Vector3.up*100,Vector3.down),out var floor,150)
                || !NavMesh.SamplePosition(floor.point,out var hit,4,-1)) continue;
            goal=hit.position;
            best=score;
            found=true;
        }
        if (!found) { visited.Clear(); return false; }
        stops++;
        hasGoal=true;
        return true;
    }

    Vector3 WalkToward(Vector3 dest)
    {
        var pos=player.position;
        via=dest;
        if (Gap(pos,dest)>3 && NavMesh.SamplePosition(pos,out var from,2,-1)
            && NavMesh.SamplePosition(dest,out var to,3,-1))
        {
            var path=new NavMeshPath();
            if (NavMesh.CalculatePath(from.position,to.position,-1,path))
                foreach (var pt in path.corners)
                    if (Gap(pos,pt)>.85f) { via=pt; break; }
        }
        return Flat(via-pos);
    }

    // Approximate a third-person field of view, with peripheral awareness at arm's reach.
    bool Visible(Vector3 point, Transform subject)
    {
        var delta=point-player.position;
        if (delta.sqrMagnitude>25 && Vector3.Dot(player.forward,Flat(delta).normalized)<.26f) return false;
        var eye=player.position+Vector3.up*.65f;
        foreach (var hit in Physics.RaycastAll(eye,point-eye,(point-eye).magnitude-.08f,~0,QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(player) && !hit.transform.IsChildOf(subject)) return false;
        return true;
    }

    bool Observe()
    {
        bool seen=false, ring=false;
        var pos=player.position;
        foreach (var hit in Physics.OverlapSphere(pos,21))
        {
            var boss=hit.GetComponentInParent<BossEncounter>();
            if (!boss || !Visible(hit.bounds.center,boss.transform)) continue;
            if (firstSeen<0)
            {
                firstSeen=Time.time;
                Debug.Log($"EXPLORE spotted area={area} search={firstSeen-areaStart:F1}s landmarks={stops} hp={player.GetComponent<CombatantHealth>().CurrentHealth}");
            }
            lastSeen=boss.transform.position;
            seenAt=Time.time;
            seen=true;
            var line=boss.GetComponentInChildren<LineRenderer>();
            if (!line || !line.enabled || Gap(pos,lastSeen)>7) continue;
            for (int i=0;i<line.positionCount;i+=4)
            {
                var pt=line.GetPosition(i);
                if (Gap(pos,pt)<5 && Visible(pt,boss.transform)) { ring=true; break; }
            }
        }
        if (ring && !warning)
        {
            noticed++;
            if (Roll(0,1)<.2f) missed++;
            else
            {
                reactAt=Time.time+Roll(.27f,.55f);
                retreatEnd=reactAt+Roll(.58f,.93f);
                retreat=Quaternion.Euler(0,Roll(-32,32),0)*Flat(pos-lastSeen).normalized;
            }
        }
        warning=ring;
        return seen;
    }

    void Decide(List<Key> keys,PlayerRuntimeStats stats)
    {
        var pos=player.position;
        bool seen=Observe();
        bool tracking=Time.time-seenAt<9 || (firstSeen>=0 && Gap(pos,lastSeen)>7);
        if (player.GetComponent<PlayerInteractionController>().CurrentTarget is BossEncounter)
        {
            keys.Add(Key.E);
            return;
        }
        if (!tracking && (!hasGoal || Gap(pos,goal)<3 || stuck>6))
        {
            if (hasGoal) visited.Add(goal);
            hasGoal=false;
            stuck=0;
            if (!PickLandmark()) return;
        }
        var dest=tracking ? lastSeen : goal;
        float range=Gap(pos,dest);
        var move=WalkToward(dest);
        if (Time.time>nextStep)
        {
            stuck=Gap(pos,anchor)<.55f && range>2.6f ? stuck+1 : 0;
            anchor=pos;
            nextStep=Time.time+.75f;
        }
        if (stuck>=2 && Time.time>nextJump) { keys.Add(Key.Space); nextJump=Time.time+1.6f; }
        if (stuck>=3) move=Quaternion.Euler(0,stuck%6<3?75:-75,0)*move;
        if (Time.time>=reactAt && Time.time<retreatEnd) move=retreat;
        else if (seen)
        {
            if (range<1.7f && Vector3.Dot(player.forward,move.normalized)>.35f) move=Vector3.zero;
            if (stats.Stamina<10) rest=true;
            if (stats.Stamina>50) rest=false;
            if (!rest && range<2.18f && Time.time>nextAttack)
            {
                keys.Add(stats.Stamina>=40 && Roll(0,1)<.17f ? Key.K : Key.J);
                nextAttack=Time.time+Roll(.57f,.78f);
            }
        }
        var forward=Flat(Camera.main.transform.forward).normalized;
        float x=Vector3.Dot(Vector3.Cross(Vector3.up,forward),move.normalized);
        float z=Vector3.Dot(forward,move.normalized);
        if (Mathf.Abs(x)>.38f) keys.Add(x>0?Key.D:Key.A);
        if (Mathf.Abs(z)>.38f) keys.Add(z>0?Key.W:Key.S);
    }

    IEnumerator Play()
    {
        var hp=player.GetComponent<CombatantHealth>();
        var stats=player.GetComponent<PlayerRuntimeStats>();
        var xp=player.GetComponent<PlayerExperience>();
        if (xp.Level!=1 || hp.CurrentHealth!=100 || stats.Attack!=12 || stats.Defense!=2 || game.Progress.IsZoneUnlocked(1))
            throw new System.InvalidOperationException("Fresh start required");
        var kb=InputSystem.AddDevice<Keyboard>();
        var keys=new List<Key>();
        start=areaStart=Time.time;
        int prev=hp.CurrentHealth;
        var old=player.position;
        Active=true;
        try
        {
            while (Time.time-start<720 && area<3)
            {
                damage+=Mathf.Max(0,prev-hp.CurrentHealth);
                if (prev>0 && hp.IsDead) { deaths++; nextReport=0; }
                if (!hp.IsDead && prev>0) distance+=Gap(old,player.position);
                old=player.position;
                prev=hp.CurrentHealth;
                if (Time.time>nextReport || game.Progress.IsBossRecruited(area))
                {
                    Debug.Log($"EXPLORE t={Time.time-start:F1} area={area} search={(firstSeen<0?Time.time-areaStart:firstSeen-areaStart):F1} hp={prev}/{hp.MaxHealth} damage={damage} deaths={deaths} rings={noticed} misses={missed} stops={stops} pos={old:F0} via={via:F0} stuck={stuck} recruited={game.Progress.IsBossRecruited(area)}");
                    nextReport=Time.time+8;
                }
                keys.Clear();
                if (game.Progress.IsBossRecruited(area))
                {
                    area++;
                    areaStart=Time.time;
                    firstSeen=-1;
                    seenAt=-100;
                    hasGoal=warning=false;
                    stops=stuck=0;
                    visited.Clear();
                }
                else if (!hp.IsDead) Decide(keys,stats);
                InputSystem.QueueStateEvent(kb,new KeyboardState(keys.ToArray()));
                yield return new WaitForSeconds(Roll(.105f,.175f));
            }
            Debug.Log($"EXPLORE END completed={game.Progress.Completed} time={Time.time-start:F1} distance={distance:F0} hp={hp.CurrentHealth} level={xp.Level} damage={damage} deaths={deaths}");
        }
        finally
        {
            if (kb.added) InputSystem.RemoveDevice(kb);
            Active=false;
        }
    }
}

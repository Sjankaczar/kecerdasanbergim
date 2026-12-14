using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterConqueror.AI
{
    public sealed class CampaignPanel : MonoBehaviour
    {
        public static bool Open { get; private set; }
        Campaign game;
        DeveloperProgressState data;
        PlayerCommandInput input;
        bool developer;
        int area;
        Vector2 scroll;
        void Start()
        {
            game = GetComponent<Campaign>();
            data = game.Progress;
            input = data.GetComponent<PlayerCommandInput>();
            input.CommandMenuRequested += Roster;
        }
        void OnDestroy()
        {
            if (input) input.CommandMenuRequested -= Roster;
            Open = false;
        }
        void Roster() => Toggle(false);
        void Toggle(bool dev)
        {
            Open = !Open || developer != dev;
            developer = dev;
            GameSounds.Play(Cue.Click);
        }
        void Update()
        {
            if (!data || Time.timeScale == 0 || data.GetComponent<CombatantHealth>().IsDead)
            {
                Open = false;
                return;
            }
            if (data.Completed)
            {
                if (developer) Open = false;
                developer = false;
            }
            else if (Keyboard.current?.f3Key.wasPressedThisFrame == true) Toggle(true);
        }
        static bool Button(string label)
        {
            if (!GUILayout.Button(label, GUILayout.Height(28))) return false;
            GameSounds.Play(Cue.Click);
            return true;
        }
        GUIStyle achievementTitle, achievementCaption;
        void DrawAchievement()
        {
            if (achievementTitle == null)
            {
                achievementTitle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold
                };
                achievementCaption = new GUIStyle(achievementTitle);
            }
            float scale = Mathf.Min(Screen.width / 540f, Mathf.Clamp(Screen.height / 900f, .8f, 1.6f));
            float width = 438 * scale;
            float x = (Screen.width - width) / 2;
            float y = Screen.height * .17f;
            Color gold = new Color(1f, .81f, .43f);
            var saved = GUI.color;
            GUI.color = gold;
            GUI.DrawTexture(new Rect(x, y, width, 86 * scale), Texture2D.whiteTexture);
            GUI.color = new Color(.075f, .105f, .13f);
            GUI.DrawTexture(new Rect(x+2, y+2, width-4, 86 * scale-4), Texture2D.whiteTexture);
            GUI.color = saved;
            achievementCaption.fontSize = Mathf.RoundToInt(13 * scale);
            achievementCaption.normal.textColor = gold;
            achievementTitle.fontSize = Mathf.RoundToInt(29 * scale);
            achievementTitle.normal.textColor = Color.white;
            GUI.Label(new Rect(x, y+9*scale, width, 24*scale), "HIDDEN ACHIEVEMENT UNLOCKED", achievementCaption);
            GUI.Label(new Rect(x, y+30*scale, width, 46*scale), "Monster Conqueror", achievementTitle);
        }
        void OnGUI()
        {
            if (!data || Time.timeScale == 0) return;
            var ally = game.Ally;
            string prompt = data.GetComponent<PlayerInteractionController>().CurrentTarget?.InteractionPrompt;
            if (data.Completed && !Open && Time.time < game.NoticeUntil + 3) DrawAchievement();
            string status = data.Completed ? "Monster Conqueror   /   Fungi recruited" :
                !string.IsNullOrEmpty(prompt) ? prompt : Time.time < game.NoticeUntil ? game.Notice :
                !data.IsZoneUnlocked(1) ? "Defeat the Love Bomb Queen" :
                !data.IsZoneUnlocked(2) ? "Defeat the Goblin Boss" : "Recruit the Fungi Boss";
            GUI.Box(new Rect(Screen.width/2f-190, Screen.height-74,380,58),
                status + (data.Completed ? "\n[Q] Roster" : "\n[Q] Roster    [F3] Developer") +
                (ally ? $"\n{Campaign.Names[ally.Area]}    {ally.Health.CurrentHealth} HP    {ally.Command} / {ally.Action}" : ""));
            if (!Open) return;
            float height = Mathf.Min(Screen.height - 90, developer ? 580 : 340);
            GUILayout.BeginArea(new Rect(Screen.width/2f-195,(Screen.height-height)/2,390,height),GUI.skin.window);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label(developer ? "DEVELOPER   /   SESSION" : "COMPANIONS   /   ACTIVE ROSTER");
            if (developer && !data.Completed) Developer();
            else
            {
                for (int i=0;i<3;i++)
                {
                    GUI.enabled = data.IsBossInRoster(i);
                    if (Button(Campaign.Names[i] + (GUI.enabled ? ally && ally.Area == i ? "   /   Active" : "" : "   /   Locked")))
                        game.Select(i);
                }
                GUI.enabled = true;
                if (ally)
                {
                    GUILayout.BeginHorizontal();
                    foreach (Companion.Order command in System.Enum.GetValues(typeof(Companion.Order)))
                        if (Button(command.ToString())) ally.Command = command;
                    GUILayout.EndHorizontal();
                    if (Button("Dismiss")) game.Select(-1);
                }
            }
            GUILayout.EndScrollView();
            if (Button("Close")) Open = false;
            GUILayout.EndArea();
        }
        static void Row(string label, float value, float step, System.Action<float> change)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}     {value:0.##}", GUILayout.Width(220));
            if (Button("-")) change(value - step);
            if (Button("+")) change(value + step);
            GUILayout.EndHorizontal();
        }
        void Developer()
        {
            var xp = data.GetComponent<PlayerExperience>();
            var stats = data.GetComponent<PlayerRuntimeStats>();
            Row("Level",xp.Level,1,v => xp.SetProgress((int)v,xp.CurrentExperience));
            Row("EXP",xp.CurrentExperience,10,v => xp.SetProgress(xp.Level,(int)v));
            Row("Materials",data.MonsterMaterials,5,v => data.AddMaterials((int)v-data.MonsterMaterials));
            float[] values = { stats.MaxHp, stats.Attack, stats.Defense, stats.MovementSpeed, stats.AttackSpeed, stats.MaxStamina };
            string[] labels = { "Max HP", "Attack", "Defense", "Move speed", "Attack speed", "Stamina" };
            float[] steps = { 25, 5, 1, .5f, .1f, 10 };
            for (int i=0;i<values.Length;i++)
                Row(labels[i], values[i], steps[i], v =>
                {
                    values[i] = v;
                    stats.SetAttributes((int)values[0], (int)values[1], (int)values[2], values[3], values[4], values[5]);
                });
            area = GUILayout.Toolbar(area, new[] { "Love Bomb", "Goblin", "Fungi" });
            Row("Threat / 45",data.GetThreat(area),5,v => data.AdjustThreat(area,(int)v-data.GetThreat(area)));
            if (area > 0 && Button(data.IsZoneUnlocked(area) ? "Lock zone" : "Unlock zone"))
            {
                data.SetZoneUnlocked(area,!data.IsZoneUnlocked(area));
                game.Refresh();
            }
            var boss = game.Bosses[area];
            if (boss && boss.isActiveAndEnabled && !boss.Defeated && Button("Defeat boss"))
                boss.GetComponent<CombatantHealth>().TakeDamage(2000000);
            if (Button(data.IsBossRecruited(area) ? "Undo recruitment" : "Mark recruited"))
            {
                data.SetBossRecruited(area,!data.IsBossRecruited(area));
                game.Refresh();
            }
            if (Button(data.IsBossInRoster(area) ? "Remove from roster" : "Add to roster"))
            {
                data.SetBossInRoster(area,!data.IsBossInRoster(area));
                game.Refresh();
            }
        }
    }
}

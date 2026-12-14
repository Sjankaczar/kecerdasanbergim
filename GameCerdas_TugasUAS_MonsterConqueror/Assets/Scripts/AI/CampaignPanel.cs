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
        Texture2D panelTexture;
        Texture2D companyCardNormal;
        Texture2D companyCardSelected;
        Texture2D[] companyBossArt = new Texture2D[3];
        GUIStyle companyTitle, companyCaption;
        void Start()
        {
            game = GetComponent<Campaign>();
            data = game.Progress;
            panelTexture = Resources.Load<Texture2D>("UI/CompanionPanel");
            companyCardNormal = Resources.Load<Texture2D>("UI/CompanyCards/CardNormal");
            companyCardSelected = Resources.Load<Texture2D>("UI/CompanyCards/CardSelected");
            string[] portraitNames = { "BossLoveBomb", "BossGoblin", "BossFungi" };
            for (int i = 0; i < 3; i++)
            {
                companyBossArt[i] = Resources.Load<Texture2D>($"UI/CompanyCards/{portraitNames[i]}");
            }
            input = data.GetComponent<PlayerCommandInput>();
            input.CommandMenuRequested += Roster;
        }
        void OnDestroy()
        {
            if (input) input.CommandMenuRequested -= Roster;
            Open = false;
        }
        void Roster() => Toggle(false);
        public static void ClosePanel() => Open = false;
        void Toggle(bool dev)
        {
            Open = !Open || developer != dev;
            developer = dev;
            GameSounds.Play(Cue.Click);
        }
        void Update()
        {
            if (MonsterConqueror.UI.UpgradePanel.Open)
            {
                Open = false;
                return;
            }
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
            if (!Open)
            {
                GUI.Box(new Rect(Screen.width/2f-190, Screen.height-74,380,58),
                    status + (data.Completed ? "\n[Q] Roster" : "\n[Q] Roster    [F3] Developer") +
                    (ally ? $"\n{Campaign.Names[ally.Area]}    {ally.Health.CurrentHealth} HP    {ally.Command} / {ally.Action}" : ""));
                return;
            }

            float panelWidth = Mathf.Min(Screen.width * 1.02f, 1900f);
            float panelHeight = Mathf.Min(Screen.height * 1.02f, panelWidth * 756f / 1344f);
            panelWidth = panelHeight * 1344f / 756f;
            const float panelScale = 1.2f;
            panelWidth *= panelScale;
            panelHeight *= panelScale;
            Rect panelRect = new Rect((Screen.width-panelWidth)/2f,
                (Screen.height-panelHeight)/2f + Screen.height * 0.035f,
                panelWidth, panelHeight);
            if (panelTexture) GUI.DrawTexture(panelRect, panelTexture, ScaleMode.StretchToFill, true);

            float height = Mathf.Min(panelHeight * 0.68f, developer ? 580f : 340f);
            float width = Mathf.Min(panelWidth * 0.58f, 620f);
            if (!developer)
            {
                DrawCompanyCards(panelRect, ally);
                return;
            }
            Rect contentRect = new Rect((Screen.width-width)/2f,
                panelRect.y + panelHeight * 0.22f, width, height);
            GUILayout.BeginArea(contentRect, GUIStyle.none);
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
        void DrawCompanyCards(Rect panelRect, Companion ally)
        {
            float cardHeight = Mathf.Min(panelRect.height * 0.72f, Screen.height * 0.49f);
            float cardWidth = cardHeight * 0.675f;
            float gap = cardWidth * 0.10f;
            float totalWidth = cardWidth * 3f + gap * 2f;
            float startX = panelRect.center.x - totalWidth * 0.5f;
            float y = panelRect.center.y - cardHeight * 0.5f;
            if (companyTitle == null)
            {
                companyTitle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true
                };
                companyCaption = new GUIStyle(companyTitle);
            }
            float scale = cardWidth / 220f;
            companyTitle.fontSize = Mathf.RoundToInt(16f * scale);
            SetTextColorForAllStates(companyTitle, new Color(.22f, .15f, .09f));
            companyCaption.fontSize = Mathf.RoundToInt(11f * scale);
            SetTextColorForAllStates(companyCaption, new Color(.35f, .27f, .17f));
            GUI.Label(new Rect(panelRect.center.x - panelRect.width * .22f,
                panelRect.y + panelRect.height * .095f, panelRect.width * .44f,
                panelRect.height * .07f), "COMPANIONS", companyTitle);
            int[] cardAreas = { 1, 0, 2 };
            for (int i = 0; i < 3; i++)
            {
                int area = cardAreas[i];
                Rect card = new Rect(startX + i * (cardWidth + gap), y, cardWidth, cardHeight);
                bool hovered = card.Contains(Event.current.mousePosition);
                bool available = data.IsBossInRoster(area);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none) && available)
                    game.Select(area);

                bool selected = hovered || (ally && ally.Area == area);
                Texture2D frame = selected ? companyCardSelected : companyCardNormal;
                if (frame) GUI.DrawTexture(card, frame, ScaleMode.StretchToFill, true);
                else GUI.Box(card, GUIContent.none);

                if (!available) GUI.color = new Color(1f, 1f, 1f, .72f);
                Texture2D art = companyBossArt[area];
                if (art)
                {
                    Rect artArea = new Rect(card.x + card.width * .13f, card.y + card.height * .10f,
                        card.width * .74f, card.height * .59f);
                    float fit = Mathf.Min(artArea.width / art.width, artArea.height / art.height);
                    Vector2 size = new Vector2(art.width * fit, art.height * fit);
                    Rect artRect = new Rect(artArea.center.x - size.x * .5f,
                        artArea.center.y - size.y * .5f, size.x, size.y);
                    GUI.DrawTexture(artRect, art, ScaleMode.StretchToFill, true);
                }
                GUI.color = Color.white;

                GUI.Label(new Rect(card.x + card.width * .10f, card.y + card.height * .75f,
                    card.width * .80f, card.height * .12f), Campaign.Names[area], companyTitle);
                string state = available ? (ally && ally.Area == area ? "ACTIVE" : "RECRUITED") : "NOT RECRUITED";
                GUI.Label(new Rect(card.x + card.width * .10f, card.y + card.height * .83f,
                    card.width * .80f, card.height * .09f), state, companyCaption);
            }
            if (ally)
            {
                float controlsWidth = Mathf.Min(panelRect.width * .64f, 680f);
                Rect controls = new Rect(panelRect.center.x - controlsWidth * .5f,
                    y + cardHeight + 6f, controlsWidth, panelRect.height * .12f);
                GUILayout.BeginArea(controls);
                GUILayout.BeginHorizontal();
                foreach (Companion.Order command in System.Enum.GetValues(typeof(Companion.Order)))
                    if (Button(command.ToString())) ally.Command = command;
                if (Button("Dismiss")) game.Select(-1);
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
            }
            if (GUI.Button(new Rect(panelRect.xMax - 100f, panelRect.yMax - 54f, 76f, 30f), "Close"))
                Open = false;
        }
        static void SetTextColorForAllStates(GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
            style.onNormal.textColor = color;
            style.onHover.textColor = color;
            style.onActive.textColor = color;
            style.onFocused.textColor = color;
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
            Row("Bone",data.BoneMaterials,5,v => data.AddBoneMaterials((int)v-data.BoneMaterials));
            Row("Meat",data.MeatMaterials,5,v => data.AddMeatMaterials((int)v-data.MeatMaterials));
            Row("Hide",data.HideMaterials,5,v => data.AddHideMaterials((int)v-data.HideMaterials));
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

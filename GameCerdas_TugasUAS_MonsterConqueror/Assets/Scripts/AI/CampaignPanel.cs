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
        Texture2D recruitPromptTexture;
        Texture2D keycapTexture;
        GUIStyle companyTitle, companyCaption, companyHeading, companionButton;
        GUIStyle recruitKeyStyle, recruitLabelStyle;
        GUIStyle developerTitle, developerRowLabel, developerToolbar, developerButton;
        float developerScale = 1f, developerRowHeight, developerLabelWidth;
        void Start()
        {
            game = GetComponent<Campaign>();
            data = game.Progress;
            panelTexture = Resources.Load<Texture2D>("UI/CompanionPanel");
            recruitPromptTexture = Resources.Load<Texture2D>("UI/TombolInteract");
            keycapTexture = CreateKeycapTexture();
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
            if (keycapTexture) Destroy(keycapTexture);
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
        void DrawRecruitPrompt(string prompt)
        {
            if (recruitKeyStyle == null)
            {
                recruitKeyStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold
                };
                recruitLabelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Clip
                };
            }
            float screenScale = Mathf.Clamp(Mathf.Min(Screen.width / 1920f, Screen.height / 1080f), .65f, 1.5f);
            float width = 760f * .7f * screenScale;
            float height = width * 416f / 2200f;
            float x = (Screen.width - width) * .5f;
            float y = Screen.height - height - 48f * screenScale;
            Rect banner = new Rect(x, y, width, height);
            if (recruitPromptTexture)
                GUI.DrawTexture(banner, recruitPromptTexture, ScaleMode.StretchToFill, true);
            else
                GUI.Box(banner, GUIContent.none);

            string label = prompt.StartsWith("[E] ") ? prompt.Substring(4) : prompt;
            label = label.ToUpperInvariant();
            float keySize = height * .34f;
            Rect keyRect = new Rect(x + width * .128f, y + (height - keySize) * .5f + 8f, keySize, keySize);
            if (keycapTexture)
                GUI.DrawTexture(keyRect, keycapTexture, ScaleMode.StretchToFill, true);
            else
                GUI.Box(keyRect, GUIContent.none);
            recruitKeyStyle.fontSize = Mathf.RoundToInt(keySize * .64f);
            SetTextColorForAllStates(recruitKeyStyle, new Color(.27f, .20f, .115f));
            GUI.Label(keyRect, "E", recruitKeyStyle);

            float labelWidth = width * .69f;
            Rect labelRect = new Rect(x + width * .21f, y + height * .23f + 8f, labelWidth, height * .54f);
            int fontSize = Mathf.RoundToInt(height * .225f);
            recruitLabelStyle.fontSize = fontSize;
            SetTextColorForAllStates(recruitLabelStyle, new Color(.29f, .22f, .13f));
            while (fontSize > 10 && recruitLabelStyle.CalcSize(new GUIContent(label)).x > labelWidth)
            {
                fontSize--;
                recruitLabelStyle.fontSize = fontSize;
            }
            GUI.Label(labelRect, label, recruitLabelStyle);
        }
        static Texture2D CreateKeycapTexture()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "InteractKeycap",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color fill = new Color32(0xF1, 0xE4, 0xC7, 0xFF);
            Color edge = new Color32(0x7A, 0x5F, 0x38, 0xFF);
            float half = size * .5f;
            float extent = half - 2f;
            float radius = size * .18f;
            float border = size * .065f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Abs(x + .5f - half) - (extent - radius);
                    float qy = Mathf.Abs(y + .5f - half) - (extent - radius);
                    float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) +
                        Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                    float distance = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    if (distance >= .5f) { texture.SetPixel(x, y, Color.clear); continue; }
                    Color color = distance > -border ? edge : fill;
                    color.a = Mathf.Clamp01(.5f - distance);
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply();
            return texture;
        }
        void OnGUI()
        {
            if (!data || Time.timeScale == 0) return;
            var ally = game.Ally;
            var target = data.GetComponent<PlayerInteractionController>().CurrentTarget;
            string prompt = target?.InteractionPrompt;
            bool recruitPrompt = target is BossEncounter boss && boss.Defeated && !string.IsNullOrEmpty(prompt);
            if (recruitPrompt)
                DrawRecruitPrompt(prompt);
            if (data.Completed && !Open && Time.time < game.NoticeUntil + 3) DrawAchievement();
            string status = data.Completed ? "Monster Conqueror   /   Fungi recruited" :
                !string.IsNullOrEmpty(prompt) && !recruitPrompt ? prompt :
                Time.time < game.NoticeUntil ? game.Notice :
                recruitPrompt ? "" :
                !data.IsZoneUnlocked(DeveloperProgressState.SecondArea) ? "Defeat the Goblin Boss" :
                !data.IsZoneUnlocked(DeveloperProgressState.FinalArea) ? "Defeat the Love Bomb Queen" : "Recruit the Fungi Boss";
            if (!Open)
            {
                string body = string.IsNullOrEmpty(status) ? "" : status + "\n";
                body += (data.Completed ? "[Q] Roster" : "[Q] Roster    [F3] Developer") +
                    (ally ? $"\n{Campaign.Names[ally.Area]}    {ally.Health.CurrentHealth} HP    {ally.Command} / {ally.Action}" : "");
                GUI.Box(new Rect(Screen.width/2f-190, Screen.height-74,380,58), body);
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

            if (!developer)
            {
                DrawCompanyCards(panelRect, ally);
                return;
            }

            // Panel developer memanfaatkan ruang panel yang luas dengan teks dan tombol lebih besar.
            float uiScale = Mathf.Clamp(panelHeight / 1282f, .7f, 1.3f);
            developerScale = uiScale;
            developerRowHeight = Mathf.Round(42f * uiScale);
            developerLabelWidth = Mathf.Round(340f * uiScale);
            float width = Mathf.Min(panelWidth * 0.58f, 1180f);
            float top = panelRect.y + panelHeight * 0.18f;
            float height = Mathf.Min(panelHeight * 0.70f,
                Mathf.Max(240f, Screen.height - top - 32f));
            Rect contentRect = new Rect((Screen.width-width)/2f, top, width, height);
            GUILayout.BeginArea(contentRect, GUIStyle.none);
            scroll = GUILayout.BeginScrollView(scroll);
            EnsureDeveloperStyles(uiScale);
            GUILayout.Label("DEVELOPER   /   SESSION", developerTitle,
                GUILayout.Height(developerRowHeight * 1.15f));
            GUILayout.Space(Mathf.Round(4f * uiScale));
            if (developer && !data.Completed) Developer();
            else
            {
                for (int i=0;i<3;i++)
                {
                    GUI.enabled = data.IsBossInRoster(i);
                    if (DeveloperButton(Campaign.Names[i] + (GUI.enabled ? ally && ally.Area == i ? "   /   Active" : "" : "   /   Locked")))
                        game.Select(i);
                }
                GUI.enabled = true;
                if (ally)
                {
                    GUILayout.BeginHorizontal();
                    foreach (Companion.Order command in System.Enum.GetValues(typeof(Companion.Order)))
                        if (DeveloperButton(command.ToString())) ally.Command = command;
                    GUILayout.EndHorizontal();
                    if (DeveloperButton("Dismiss")) game.Select(-1);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.Space(Mathf.Round(4f * uiScale));
            if (DeveloperButton("Close")) Open = false;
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
                companyHeading = new GUIStyle(companyTitle);
            }
            float scale = cardWidth / 220f;
            companyTitle.fontSize = Mathf.RoundToInt(16f * scale);
            SetTextColorForAllStates(companyTitle, new Color(.22f, .15f, .09f));
            // Judul panel dibuat lebih besar dan sedikit lebih turun agar pas di tengah pita atas.
            companyHeading.fontSize = Mathf.RoundToInt(21f * scale);
            SetTextColorForAllStates(companyHeading, new Color(.22f, .15f, .09f));
            companyCaption.fontSize = Mathf.RoundToInt(11f * scale);
            SetTextColorForAllStates(companyCaption, new Color(.35f, .27f, .17f));
            GUI.Label(new Rect(panelRect.center.x - panelRect.width * .22f,
                panelRect.y + panelRect.height * .100f, panelRect.width * .44f,
                panelRect.height * .08f), "COMPANIONS", companyHeading);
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
                float buttonHeight = Mathf.Clamp(cardHeight * .16f, 40f, 72f);
                if (companionButton == null)
                    companionButton = new GUIStyle(GUI.skin.button)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontStyle = FontStyle.Bold,
                        wordWrap = false
                    };
                companionButton.fontSize = Mathf.RoundToInt(Mathf.Clamp(buttonHeight * .36f, 14f, 22f));
                float controlsWidth = Mathf.Min(totalWidth, 1040f);
                Rect controls = new Rect(panelRect.center.x - controlsWidth * .5f,
                    y + cardHeight + 16f, controlsWidth, buttonHeight + 8f);
                GUILayout.BeginArea(controls);
                GUILayout.BeginHorizontal();
                foreach (Companion.Order command in System.Enum.GetValues(typeof(Companion.Order)))
                {
                    if (GUILayout.Button(command.ToString(), companionButton,
                            GUILayout.ExpandWidth(true), GUILayout.Height(buttonHeight)))
                    {
                        ally.Command = command;
                        GameSounds.Play(Cue.Click);
                    }
                }
                if (GUILayout.Button("Dismiss", companionButton,
                        GUILayout.ExpandWidth(true), GUILayout.Height(buttonHeight)))
                {
                    game.Select(-1);
                    GameSounds.Play(Cue.Click);
                }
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
        void EnsureDeveloperStyles(float scale)
        {
            if (developerTitle == null)
            {
                developerTitle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold
                };
                SetTextColorForAllStates(developerTitle, new Color(.22f, .15f, .09f));
                developerRowLabel = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold
                };
                SetTextColorForAllStates(developerRowLabel, new Color(.25f, .17f, .10f));
                developerToolbar = new GUIStyle(GUI.skin.button)
                {
                    alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold
                };
                developerButton = new GUIStyle(GUI.skin.button)
                {
                    alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold
                };
            }
            developerTitle.fontSize = Mathf.RoundToInt(26f * scale);
            developerRowLabel.fontSize = Mathf.RoundToInt(20f * scale);
            developerToolbar.fontSize = Mathf.RoundToInt(19f * scale);
            developerButton.fontSize = Mathf.RoundToInt(19f * scale);
        }
        bool DeveloperButton(string label)
        {
            if (!GUILayout.Button(label, developerButton,
                    GUILayout.ExpandWidth(true), GUILayout.Height(developerRowHeight))) return false;
            GameSounds.Play(Cue.Click);
            return true;
        }
        void Row(string label, float value, float step, System.Action<float> change)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}     {value:0.##}", developerRowLabel,
                GUILayout.Width(developerLabelWidth), GUILayout.Height(developerRowHeight));
            if (DeveloperButton("-")) change(value - step);
            if (DeveloperButton("+")) change(value + step);
            GUILayout.EndHorizontal();
        }
        void Developer()
        {
            EnsureDeveloperStyles(developerScale);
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
            {
                int index = i;
                Row(labels[index], values[index], steps[index], v =>
                {
                    values[index] = v;
                    stats.SetAttributes((int)values[0], (int)values[1], (int)values[2], values[3], values[4], values[5]);
                });
            }
            area = GUILayout.Toolbar(area, new[] { "Love Bomb", "Goblin", "Fungi" }, developerToolbar, GUILayout.Height(developerRowHeight));
            Row("Threat / 45",data.GetThreat(area),5,v => data.AdjustThreat(area,(int)v-data.GetThreat(area)));
            if (area != DeveloperProgressState.StartArea && DeveloperButton(data.IsZoneUnlocked(area) ? "Lock zone" : "Unlock zone"))
            {
                data.SetZoneUnlocked(area,!data.IsZoneUnlocked(area));
                game.Refresh();
            }
            var boss = game.Bosses[area];
            if (boss && boss.isActiveAndEnabled && !boss.Defeated && DeveloperButton("Defeat boss"))
                boss.GetComponent<CombatantHealth>().TakeDamage(2000000);
            if (DeveloperButton(data.IsBossRecruited(area) ? "Undo recruitment" : "Mark recruited"))
            {
                data.SetBossRecruited(area,!data.IsBossRecruited(area));
                game.Refresh();
            }
            if (DeveloperButton(data.IsBossInRoster(area) ? "Remove from roster" : "Add to roster"))
            {
                data.SetBossInRoster(area,!data.IsBossInRoster(area));
                game.Refresh();
            }
        }
    }
}

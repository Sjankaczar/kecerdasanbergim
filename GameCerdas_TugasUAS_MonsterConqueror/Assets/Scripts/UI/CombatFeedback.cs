using MonsterConqueror.AI;
using UnityEngine;

namespace MonsterConqueror.UI
{
    // Keep impacts independent of the target, including hits that destroy it.
    [DisallowMultipleComponent]
    public sealed class CombatFeedback : MonoBehaviour
    {
        private struct Impact
        {
            public Vector3 position;
            public float time, drift;
            public string label;
            public Color tint;
            public bool critical;
        }

        private readonly Impact[] hits = new Impact[24];
        private int cursor;
        private GUIStyle style;
        private float hurtAt = float.NegativeInfinity;

        private void OnEnable() => CombatantHealth.Hit += Show;
        private void OnDisable() => CombatantHealth.Hit -= Show;

        private void Show(CombatantHealth victim, int damage, bool critical)
        {
            if (!victim || damage <= 0) return;
            bool player = victim.gameObject == gameObject;
            if (player) hurtAt = Time.time;
            Vector3 center = victim.transform.position;
            if (victim.TryGetComponent<Collider>(out var collider) && collider.enabled)
                center = collider.bounds.center;
            hits[cursor] = new Impact
            {
                position = center, time = Time.time, critical = critical,
                drift = (cursor % 2 == 0 ? 1 : -1) * (24 + cursor % 3 * 8),
                label = critical ? "CRIT!  " + damage : "-" + damage,
                tint = player ? new Color(1f,.32f,.27f) : critical ? new Color(1f,.78f,.14f) :
                    victim.GetComponent<Companion>() ? new Color(.45f,.9f,1f) : Color.white
            };
            cursor = (cursor + 1) % hits.Length;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Time.timeScale <= 0 ||
                CampaignPanel.Open || UpgradePanel.Open) return;
            Camera camera = Camera.main;
            if (!camera) return;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow, wordWrap = false };
            Color saved = GUI.color;
            Matrix4x4 matrix = GUI.matrix;
            float scale = Mathf.Clamp(Screen.height / 900f,.78f,1.7f);
            float hurt = 1 - Mathf.Clamp01((Time.time - hurtAt) / .32f);
            if (hurt > 0)
            {
                for (int i = 1; i <= 10; i++)
                {
                    GUI.color = new Color(.93f,.04f,.09f,.068f*hurt);
                    float width = Screen.width * .013f * i;
                    GUI.DrawTexture(new Rect(0,0,width,Screen.height),Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(Screen.width-width,0,width,Screen.height),Texture2D.whiteTexture);
                }
            }
            foreach (var hit in hits)
            {
                float t = (Time.time - hit.time) / .84f;
                if (hit.label == null || t >= 1 || t < 0) continue;
                Vector3 p = camera.WorldToScreenPoint(hit.position);
                if (p.z <= 0 || p.x < 0 || p.x > Screen.width || p.y < 0 || p.y > Screen.height) continue;
                Vector2 pos = new Vector2(p.x,Screen.height-p.y);
                float burst = t / .24f;
                if (burst < 1)
                {
                    GUI.color = Color.Lerp(new Color(1,.65f,.22f),hit.tint,.45f);
                    for (int i = 0; i < 8; i++)
                    {
                        GUIUtility.RotateAroundPivot(i*45f+hit.drift,pos);
                        GUI.DrawTexture(new Rect(pos.x+(3+burst*33)*scale,pos.y-scale,
                            (i%2==0 ? 24 : 13)*(1-burst)*scale,3*scale),Texture2D.whiteTexture);
                        GUI.matrix = matrix;
                    }
                }
                float alpha = 1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,1,t));
                float pop = 1 + .35f*(1-Mathf.Clamp01(t*6));
                style.fontSize = Mathf.RoundToInt((hit.critical ? 33 : 25)*scale*pop);
                pos += new Vector2(hit.drift*(.4f+t), -32-76*t*(2-t))*scale;
                Rect rect = new Rect(pos.x-110*scale,pos.y-30*scale,220*scale,60*scale);
                GUI.color = Color.white;
                style.normal.textColor = new Color(.09f,.025f,.08f,alpha);
                for (int i=0;i<4;i++)
                {
                    Rect edge = rect;
                    edge.position += new Vector2(i%2==0 ? -1 : 1,i<2 ? -1 : 1)*1.6f*scale;
                    GUI.Label(edge,hit.label,style);
                }
                style.normal.textColor = new Color(hit.tint.r,hit.tint.g,hit.tint.b,alpha);
                GUI.Label(rect,hit.label,style);
            }
            GUI.color = saved;
        }
    }
}

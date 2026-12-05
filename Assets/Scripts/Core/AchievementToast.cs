using System.Collections.Generic;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 업적을 달성하면 화면 오른쪽 위에 금빛 알림 한 장 (스팀 알림 자리와 겹치지 않게 위쪽). 여러 개면 차례로 3초씩.
    // 판·도시·쉼터 어디서든 보이도록 씬과 상관없이 하나만 둔다 (처음 달성할 때 만든다). 일시정지(timeScale 0) 중에도 시간이 간다.
    public class AchievementToast : MonoBehaviour
    {
        private const float ShowSeconds = 3f;
        private const float SlideSeconds = 0.25f;
        private const int MaxQueue = 8; // 예전 저장을 처음 맞춰 볼 때 한꺼번에 여러 개가 와도 알림이 너무 길어지지 않게

        private static AchievementToast instance;
        private readonly Queue<AchievementDefinition> queue = new Queue<AchievementDefinition>();
        private AchievementDefinition current;
        private float shownAt = -1f;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;

        public static void Show(AchievementDefinition def)
        {
            if (instance == null)
            {
                var go = new GameObject("AchievementToast");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<AchievementToast>();
            }
            if (instance.queue.Count < MaxQueue) instance.queue.Enqueue(def);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Update()
        {
            if (shownAt >= 0f && Time.unscaledTime - shownAt < ShowSeconds) return;
            shownAt = -1f;
            if (queue.Count == 0) return;
            current = queue.Dequeue();
            shownAt = Time.unscaledTime;
            GameAudio.PlaySfx("RelicNew", 0.6f, 0f);
        }

        private void OnGUI()
        {
            if (shownAt < 0f) return;
            GUI.depth = -100; // 다른 창 위에
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, richText = true };
                titleStyle.normal.textColor = new Color(1f, 0.86f, 0.35f);
                bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
                bodyStyle.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            }
            float age = Time.unscaledTime - shownAt;
            // 오른쪽에서 미끄러져 들어와 끝에 다시 나간다
            float slideIn = Mathf.Clamp01(age / SlideSeconds);
            float slideOut = Mathf.Clamp01((ShowSeconds - age) / SlideSeconds);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Min(slideIn, slideOut));
            const float width = 280f, height = 62f;
            float x = Screen.width - (width + 12f) * t;
            var rect = new Rect(x, 12f, width, height);

            var previous = GUI.color;
            GUI.color = new Color(0.12f, 0.08f, 0.2f, 0.9f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.8f, 0.3f, 0.95f);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 4f, rect.height), Texture2D.whiteTexture); // 왼쪽 금빛 띠
            GUI.color = previous;
            GUI.Label(new Rect(rect.x + 14f, rect.y + 6f, width - 20f, 22f), $"★ 업적 달성 — {current.Name}", titleStyle);
            GUI.Label(new Rect(rect.x + 14f, rect.y + 28f, width - 20f, 30f), current.Description, bodyStyle);
        }
    }
}

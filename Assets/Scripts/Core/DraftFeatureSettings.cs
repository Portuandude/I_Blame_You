using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 가안 켜기·끄기 저장 (Chunks/DraftFeatures 값을 PlayerPrefs에). 게임을 켤 때 한 번 읽고, 창에서 바꿀 때마다 저장한다.
    // 저장이 없으면 모두 켬 (지금까지와 같음).
    public static class DraftFeatureSettings
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            DraftFeatures.Reset();
            foreach (var feature in DraftFeatures.All)
                DraftFeatures.Set(feature, PlayerPrefs.GetInt(DraftFeatures.PrefKey(feature), 1) != 0);
        }

        public static void Set(DraftFeature feature, bool on)
        {
            DraftFeatures.Set(feature, on);
            PlayerPrefs.SetInt(DraftFeatures.PrefKey(feature), on ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void TurnAllOn()
        {
            foreach (var feature in DraftFeatures.All) PlayerPrefs.DeleteKey(DraftFeatures.PrefKey(feature));
            DraftFeatures.Reset();
            PlayerPrefs.Save();
        }
    }
}

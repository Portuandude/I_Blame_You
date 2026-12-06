using System.Collections.Generic;
using UnityEngine;

namespace IBlameYou.Systems
{
    // 스킬/투사체 이펙트 스프라이트를 LevelArtConfig에서 꺼내 쓰고, 아직 생성 전이면 원형 스프라이트로 대신한다.
    public static class EffectLibrary
    {
        private static LevelArtConfig config;
        private static bool loaded;

        public static LevelArtConfig Config
        {
            get
            {
                if (!loaded)
                {
                    config = Resources.Load<LevelArtConfig>("LevelArtConfig");
                    loaded = true;
                }

                return config;
            }
        }

        public static Sprite[] SpellFrames(Element element)
        {
            var c = Config;
            if (c == null) return null;
            switch (element)
            {
                case Element.Fire: return NullIfEmpty(c.fireballFrames);
                case Element.Water: return NullIfEmpty(c.waterLanceFrames);
                case Element.Wind: return NullIfEmpty(c.windGustFrames);
                case Element.Earth: return NullIfEmpty(c.earthSpikeFrames);
                default: return NullIfEmpty(c.arcaneOrbFrames);
            }
        }

        // 방어막·순간이동·베기는 Resources/Effects 아래 새 그림(Tools/ArtGen/generate_skill_fx.py)을 먼저 쓰고, 없으면 LevelArtConfig의 옛 프레임.
        // 크기·프레임 수·중심 피벗·100px=1유닛이 옛 프레임과 같아서 재생 속도와 크기는 그대로다.
        public static Sprite[] ShieldFrames => LoadRuntimeFrames("Effects/Shield") ?? (Config != null ? NullIfEmpty(Config.shieldFrames) : null);
        public static Sprite[] TeleportFrames => LoadRuntimeFrames("Effects/Teleport") ?? (Config != null ? NullIfEmpty(Config.teleportFrames) : null);
        public static Sprite[] ArrowFrames => Config != null ? NullIfEmpty(Config.arrowFrames) : null;
        public static Sprite[] SlashFrames => LoadRuntimeFrames("Effects/Slash") ?? (Config != null ? NullIfEmpty(Config.slashFrames) : null);

        // frames가 있으면 프레임 애니메이션을, 없으면 원형 스프라이트에 색을 입혀 보여준다.
        public static SpriteRenderer CreateVisual(Transform parent, string name, Sprite[] frames, float fps, bool loop,
            Color fallbackColor, float fallbackSize, int sortingOrder = 5, bool destroyAtEnd = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = sortingOrder;

            if (frames != null && frames.Length > 0)
            {
                go.AddComponent<SpriteFrameAnimator>().Play(frames, fps, loop, destroyAtEnd);
            }
            else
            {
                renderer.sprite = SolidSpriteFactory.CreateCircle();
                renderer.color = fallbackColor;
                go.transform.localScale = new Vector3(fallbackSize, fallbackSize, 1f);
                if (destroyAtEnd) Object.Destroy(go, 0.4f);
            }

            return renderer;
        }

        // 제자리에서 한 번 재생하고 사라지는 이펙트 (순간이동 연기, 베기 등).
        public static void PlayOneShot(Vector3 position, Sprite[] frames, float fps, Color fallbackColor, float fallbackSize,
            bool flipX = false, float scale = 1f, int sortingOrder = 6)
        {
            var root = new GameObject("OneShotEffect");
            root.transform.position = position;
            root.transform.localScale = new Vector3(flipX ? -scale : scale, scale, 1f);
            CreateVisual(root.transform, "Visual", frames, fps, false, fallbackColor, fallbackSize, sortingOrder, destroyAtEnd: true);
            Object.Destroy(root, frames != null && frames.Length > 0 ? frames.Length / fps + 0.05f : 0.45f);
        }

        // ---- Resources/Effects 아래의 런타임 이펙트 (Generate 없이 바로 쓰는 마법 비행/적중 프레임) ----

        public const float RuntimePixelsPerUnit = 100f;
        private static readonly Dictionary<string, Sprite[]> RuntimeFrames = new Dictionary<string, Sprite[]>();

        // 마법 투사체가 날아가는 동안 반복 재생할 프레임. Resources에 없으면 LevelArtConfig 것을 쓴다.
        public static Sprite[] FlightFrames(Element element) =>
            LoadRuntimeFrames(PathFor(FlightPaths, "Effects/Px/Flight/", element)) ?? SpellFrames(element);

        // 마법 전용 그림 (pixelfx, Resources/Effects/Px/Spell/<name>/). ground면 아래 가운데 피벗 (땅에 서는 그림). 없으면 null.
        public static Sprite[] SpellArt(string name, bool ground = false) =>
            string.IsNullOrEmpty(name) ? null : LoadRuntimeFrames($"Effects/Px/Spell/{name}", ground ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f));

        // 마법이 적이나 벽에 맞았을 때 한 번 재생할 프레임.
        public static Sprite[] HitFrames(Element element) => LoadRuntimeFrames(PathFor(HitPaths, "Effects/Px/Hit/", element));

        public static void PlayHit(Element element, Vector3 position, float scale = 1f)
        {
            PlayOneShot(position, HitFrames(element), 20f, ElementInfo.Color(element), 0.8f * scale, false, scale);
        }

        // 마법을 쏠 때 손 앞에 빛이 모였다 터지는 프레임 (Tools/ArtGen/generate_magic_fx.py).
        public static Sprite[] CastFrames(Element element) => LoadRuntimeFrames(PathFor(CastPaths, "Effects/Px/Cast/", element));

        public static void PlayCast(Element element, Vector3 position, bool flipX = false, float scale = 0.8f)
        {
            var frames = CastFrames(element);
            if (frames == null) return; // 발사 그림이 없으면 예전처럼 바로 날아간다
            PlayOneShot(position, frames, 24f, ElementInfo.Color(element), 0.5f, flipX, scale);
        }

        private static string ElementFolder(Element element) => element.ToString();

        // 속성별 경로 문자열을 한 번만 만든다 (투사체 발사·적중마다 보간·Enum.ToString으로 새 문자열을 만들던 것)
        private static readonly Dictionary<Element, string> FlightPaths = new Dictionary<Element, string>();
        private static readonly Dictionary<Element, string> HitPaths = new Dictionary<Element, string>();
        private static readonly Dictionary<Element, string> CastPaths = new Dictionary<Element, string>();

        private static string PathFor(Dictionary<Element, string> cache, string prefix, Element element)
        {
            if (!cache.TryGetValue(element, out var path))
            {
                path = prefix + ElementFolder(element);
                cache[element] = path;
            }
            return path;
        }

        // Resources/<path>/ 의 PNG를 이름순으로 읽어 중심 피벗 스프라이트로 만든다 (100px = 1유닛).
        // 텍스처로 읽어 직접 스프라이트를 만들기 때문에 임포트 설정(Sprite/Default)에 상관없이 동작한다.
        public static Sprite[] LoadRuntimeFrames(string path) => LoadRuntimeFrames(path, new Vector2(0.5f, 0.5f));

        // 피벗을 정해서 읽는다 (예: 적 그림처럼 발밑 = 아래 가운데 (0.5, 0)). 피벗마다 따로 기억한다.
        public static Sprite[] LoadRuntimeFrames(string path, Vector2 pivot)
        {
            string key = pivot == new Vector2(0.5f, 0.5f) ? path : $"{path}|{pivot.x:0.###},{pivot.y:0.###}";
            // 도메인 리로드 없이 다시 플레이하면 지난 플레이에서 만든 스프라이트가 파괴된 채 남으므로 그때는 다시 만든다
            if (RuntimeFrames.TryGetValue(key, out var cached) && (cached == null || cached.Length == 0 || cached[0] != null)) return cached;

            var textures = Resources.LoadAll<Texture2D>(path);
            bool pixelArt = IsPixelFxFolder(path);
            Sprite[] frames = null;
            if (textures != null && textures.Length > 0)
            {
                System.Array.Sort(textures, (a, b) => string.CompareOrdinal(a.name, b.name));
                frames = new Sprite[textures.Length];
                for (int i = 0; i < textures.Length; i++)
                {
                    var texture = textures[i];
                    if (pixelArt) texture.filterMode = FilterMode.Point; // pixelfx 픽셀 그림은 흐리지 않게
                    frames[i] = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), pivot,
                        RuntimePixelsPerUnit);
                    frames[i].name = texture.name;
                }
            }

            RuntimeFrames[key] = frames;
            return frames;
        }

        // pixelfx로 만든 그림 폴더 (Tools/PixelFx/recipes.json의 dest = Resources/Effects/Px/)
        private static bool IsPixelFxFolder(string path) => path.StartsWith("Effects/Px/");

        private static Sprite[] NullIfEmpty(Sprite[] frames) => frames != null && frames.Length > 0 ? frames : null;
    }
}

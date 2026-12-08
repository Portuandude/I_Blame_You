using IBlameYou.Enemies;
using IBlameYou.Player;
using IBlameYou.Systems;
using UnityEngine;

namespace IBlameYou.Core
{
    // 아루·벨 한마디 말풍선 (규칙·글은 Chunks/BanterRule, 2026-12-06 자동 개발 가안).
    // 판 안 몇몇 순간(스테이지 첫 방·보스/중간보스/퍼즐/마을 방에 처음 들어감·체력 낮음·정예/중간보스 처치·스테이지 클리어)에
    // 플레이어 머리 위에 둘이 한 줄씩 주고받는다. 인과율이 오르면 어두운 대화 (K3). 플레이를 막지 않는다 (입력·시간을 멈추지 않음).
    // 씬에 하나 스스로 생긴다. 방 격자 스테이지(ChunkStreamer), 걸어 다니는 쉼터(RestArea, 도착 한마디), 판을 마치고 온 도시 광장(CityPlaza, 한마디)에서만 말한다
    // — 시작 화면에서 온 광장·기능 테스트·온라인 친구 화면에서는 말하지 않는다.
    // 말풍선은 월드 글자(TextMesh)라 마을 NPC 말풍선과 같은 모양 (그림은 자리 표시 — 단색 상자).
    public class Banter : MonoBehaviour
    {
        private const float BubbleHeight = 2.3f;
        private const float BubbleScale = 0.5f;
        private const float GlyphWidth = 0.3f * BubbleScale;
        private const float SearchInterval = 1f;
        private const float MidBossCheckDelay = 1f;

        private static readonly Color OutlineColor = new Color(0.094f, 0.078f, 0.102f);
        private static readonly Color BackColor = new Color(1f, 0.957f, 0.839f);
        private static readonly Color AruColor = new Color(0.86f, 0.42f, 0.12f);  // 아루: 주황
        private static readonly Color BelColor = new Color(0.16f, 0.42f, 0.78f);  // 벨: 파랑

        private ChunkStreamer streamer;
        private HubRoom hub; // 쉼터·도시 광장: 도착 한마디만
        private PlayerMovement player;
        private HealthSystem health;
        private float nextSearch;
        private readonly bool[] saidThisStage = new bool[BanterRule.MomentCount];
        private float lastEnd = -1000f;        // 지난 대화가 끝난 시각 (Time.time)
        private float lastLowHealth = -1000f;
        private bool wasLow;
        private int talkCount;
        private int runSalt;

        private BanterMoment? pending;
        private float pendingAt;
        private float midBossCheckAt = -1f;

        private BanterLine[] lines;
        private int lineIndex;
        private float lineLeft;

        private GameObject bubble;
        private TextMesh label;
        private Transform back, edge;

        private static Banter instance;

        // 다른 곳에서 알리는 순간 (A·B 선택지 룰렛 — UI/SkillHUD.Choice). 스테이지가 없거나 말할 수 없는 모드면 무시.
        public static void Notify(BanterMoment moment, float delay = 0.4f)
        {
            if (instance == null || instance.streamer == null || !instance.Allowed) return;
            instance.Request(moment, delay);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindFirstObjectByType<Banter>() != null) return;
            var go = new GameObject("Banter");
            DontDestroyOnLoad(go);
            go.AddComponent<Banter>();
        }

        private void OnEnable()
        {
            instance = this;
            EnemyController.Killed += OnKilled;
            StageEvents.Cleared += OnCleared;
            MonsterCodexLog.NewEntry += OnNewMonster;
            NetSnare.Caught += OnNetSnared;
            CursedChest.Awakened += OnCursedChest;
            BombGoblinController.FireDetonated += OnBombFired;
            BombGoblinController.Defused += OnBombDefused;
            IBlameYou.Puzzles.CounterSeal.HintShown += OnCounterHint;
            IBlameYou.Puzzles.LanternPuzzle.Faded += OnLanternFaded;
            KoboldShamanController.HealInterrupted += OnShamanDrumStopped;
            BurrowKoboldController.Flushed += OnBurrowFlushed;
            EliteAffixMark.Frenzy += OnEliteFrenzy;
            ForestBatController.ShotDownAloft += OnBatShotDown;
            AruMelee.ComboStruck += OnComboStruck;
            IBlameYou.Puzzles.WispPuzzle.Snuffed += OnWispSnuffed;
            ArenaZone.FlawlessCleared += OnFlawlessCleared;
            IBlameYou.Puzzles.ShadowStep.FireRevealed += OnShadowLit;
            Stalactite.EnemyCrushed += OnTrapCrush;
            FlameJetTrap.Doused += OnFlameDoused;
            ArrowTrap.Plugged += OnArrowPlugged;
            AruMelee.Parried += OnArrowParried;
            ChunkStreamer.TwinCrystalsSolved += OnTwinCrystals;
            ChunkStreamer.BloodOffered += OnBloodOffered;
            ArenaZone.ChallengeCleared += OnChallengeWon;
            BountyMark.Claimed += OnBountyClaimed;
            ChunkStreamer.WishMade += OnWishMade;
            ElementReactions.Reacted += OnElementReaction;
            IBlameYou.Puzzles.EchoBellPuzzle.Missed += OnEchoMissed;
        }

        private void OnDisable()
        {
            EnemyController.Killed -= OnKilled;
            StageEvents.Cleared -= OnCleared;
            MonsterCodexLog.NewEntry -= OnNewMonster;
            NetSnare.Caught -= OnNetSnared;
            CursedChest.Awakened -= OnCursedChest;
            BombGoblinController.FireDetonated -= OnBombFired;
            BombGoblinController.Defused -= OnBombDefused;
            IBlameYou.Puzzles.CounterSeal.HintShown -= OnCounterHint;
            IBlameYou.Puzzles.LanternPuzzle.Faded -= OnLanternFaded;
            KoboldShamanController.HealInterrupted -= OnShamanDrumStopped;
            BurrowKoboldController.Flushed -= OnBurrowFlushed;
            EliteAffixMark.Frenzy -= OnEliteFrenzy;
            ForestBatController.ShotDownAloft -= OnBatShotDown;
            AruMelee.ComboStruck -= OnComboStruck;
            IBlameYou.Puzzles.WispPuzzle.Snuffed -= OnWispSnuffed;
            ArenaZone.FlawlessCleared -= OnFlawlessCleared;
            IBlameYou.Puzzles.ShadowStep.FireRevealed -= OnShadowLit;
            Stalactite.EnemyCrushed -= OnTrapCrush;
            FlameJetTrap.Doused -= OnFlameDoused;
            ArrowTrap.Plugged -= OnArrowPlugged;
            AruMelee.Parried -= OnArrowParried;
            ChunkStreamer.TwinCrystalsSolved -= OnTwinCrystals;
            ChunkStreamer.BloodOffered -= OnBloodOffered;
            ArenaZone.ChallengeCleared -= OnChallengeWon;
            BountyMark.Claimed -= OnBountyClaimed;
            ChunkStreamer.WishMade -= OnWishMade;
            ElementReactions.Reacted -= OnElementReaction;
            IBlameYou.Puzzles.EchoBellPuzzle.Missed -= OnEchoMissed;
            if (streamer != null) streamer.RoomEntered -= OnRoomEntered;
        }

        private bool Allowed => !GameSession.FeatureTest && !Net.NetSession.IsClient && ComfortSettings.BanterOn; // 화면 설정 "아루·벨 한마디"로 끌 수 있다

        private bool Talking => lines != null;

        // 쉼터·광장 창(상인·수정 탑·아카데미·메뉴)은 시간을 멈추지 않으므로, 열린 동안 말풍선을 숨기고 줄 시간도 멈춘다 (리뷰 LOW)
        private bool HubWindowOpen => hub != null && hub.Locked;

        private void Update()
        {
            if (!Allowed)
            {
                StopTalking();
                return;
            }
            FindStage();
            if (streamer == null && hub == null || player == null || health != null && health.IsDead) // 쓰러지면 말풍선도 닫는다 (리뷰 LOW)
            {
                StopTalking();
                return;
            }

            // 체력이 25% 아래로 처음 떨어지는 순간 (다시 올라갔다 떨어지면 또, 쿨다운은 규칙이 본다)
            if (health != null && health.Max > 0f)
            {
                bool low = !health.IsDead && health.Current / health.Max < BanterRule.LowHealthRatio;
                if (low && !wasLow) Request(BanterMoment.LowHealth, 0.2f);
                wasLow = low;
            }

            if (midBossCheckAt >= 0f && Time.time >= midBossCheckAt)
            {
                midBossCheckAt = -1f;
                if (!AnyMidBossAlive()) Request(BanterMoment.MidBossDown, 0f);
            }

            if (pending.HasValue && Time.time >= pendingAt)
            {
                var moment = pending.Value;
                pending = null;
                TrySpeak(moment);
            }

            if (Talking && !HubWindowOpen)
            {
                lineLeft -= Time.deltaTime;
                if (lineLeft <= 0f)
                {
                    lineIndex++;
                    if (lineIndex >= lines.Length) StopTalking();
                    else ShowLine();
                }
            }
        }

        private void LateUpdate()
        {
            if (bubble == null) return;
            bool show = Talking && player != null && Time.timeScale > 0f && !HubWindowOpen; // 창이 열려 멈춘 동안은 숨김 (시간도 멈춰 이어서 나온다)
            if (bubble.activeSelf != show) bubble.SetActive(show);
            if (show) bubble.transform.position = player.transform.position + Vector3.up * BubbleHeight;
        }

        // 스테이지(방 격자)와 플레이어를 찾는다. 새 스테이지면 순간 기록을 지우고 "스테이지 첫 방"을 건다.
        private void FindStage()
        {
            if ((streamer != null || hub != null) && player != null) return;
            if (Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + SearchInterval;
            if (streamer == null && hub == null)
            {
                BanterMoment? arrive = null;
                HubRoom found = FindFirstObjectByType<RestArea>();
                if (found != null) arrive = BanterMoment.RestArrive;
                else
                {
                    var plaza = FindFirstObjectByType<CityPlaza>();
                    if (plaza != null && plaza.Arrival == CityArrival.AfterRun) { found = plaza; arrive = BanterMoment.CityAfterRun; }
                }
                if (found != null && found.Body != null && arrive.HasValue)
                {
                    hub = found;
                    player = found.Body;
                    health = null; // 쉼터·광장 몸의 체력 바는 보여 주기만 하므로 체력 낮음 한마디는 하지 않는다
                    pending = null;
                    StopTalking();
                    saidThisStage[(int)arrive.Value] = false;
                    Request(arrive.Value, arrive.Value == BanterMoment.CityAfterRun ? 3f : 1.5f); // 광장은 탑지기 한마디를 먼저 읽게
                    return;
                }
            }
            if (streamer == null)
            {
                var found = FindFirstObjectByType<ChunkStreamer>();
                if (found == null || !found.IsRoomMode) return;
                streamer = found;
                streamer.RoomEntered += OnRoomEntered;
                runSalt = Random.Range(0, 100000);
                for (int i = 0; i < saidThisStage.Length; i++) saidThisStage[i] = false;
                wasLow = false;
                midBossCheckAt = -1f;
                pending = null;
                StopTalking();
                Request(BanterRule.StartMoment(GameSession.Stage), BanterRule.FirstDelay + 0.8f);
            }
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerMovement>();
                health = player != null ? player.GetComponent<HealthSystem>() : null;
            }
        }

        private void OnRoomEntered(int index)
        {
            if (streamer == null || streamer.Rooms == null || index < 0 || index >= streamer.Rooms.Rooms.Count) return;
            var moment = BanterRule.ForRoom(streamer.Rooms.Rooms[index].Kind, GameSession.Stage);
            // 보물 고블린이 있는 방이면 그쪽이 먼저 (방 종류와 상관없이 판에 한 마리)
            if (streamer.HasTreasureGoblin(index) || streamer.HasWaitingTreasureGoblin(index)) moment = BanterMoment.TreasureGoblin;
            if (moment.HasValue) Request(moment.Value, BanterRule.FirstDelay);
        }

        private void OnKilled(EnemyController enemy, float experience)
        {
            if (enemy == null || streamer == null || !Allowed) return;
            switch (RunGold.RankOf(enemy))
            {
                case EnemyRank.Elite:
                    Request(BanterMoment.EliteDown, 0.6f);
                    break;
                case EnemyRank.MidBoss:
                    midBossCheckAt = Time.time + MidBossCheckDelay; // 쌍둥이 기사는 둘 다 쓰러져야
                    break;
            }
        }

        // 처음 보는 적을 쓰러뜨렸다 (몬스터 도감에 올랐다). 정예 한마디와 겹치면 먼저 온 쪽 (둘 다 덜 중요한 순간)
        private void OnNewMonster(StageEnemy kind)
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.NewMonster, 0.8f);
        }

        // 코볼트 그물에 걸림 (스테이지마다 한 번, 간격 지킴)
        private void OnNetSnared()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.NetSnared, 0.3f);
        }

        // 저주받은 상자를 깨움 (정예 경고 알림 뒤)
        private void OnCursedChest()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.CursedChest, 1f);
        }

        // 폭탄 고블린을 불로 터뜨림 / 물로 끔, 상성 금고 힌트 (2026-12-06, 스테이지마다 한 번씩, 간격 지킴)
        private void OnBombFired()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.BombFired, 0.6f);
        }

        private void OnBombDefused()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.BombDefused, 0.4f);
        }

        // 코볼트 주술사 북 끊기 / 떠도는 정령 모두 꺼짐 (2026-12-07)
        private void OnShamanDrumStopped()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.ShamanDrumStopped, 0.4f);
        }

        private void OnBurrowFlushed()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.BurrowFlushed, 0.4f);
        }

        private void OnComboStruck(int count)
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.ComboStrike, 0.4f);
        }

        private void OnBatShotDown()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.BatShotDown, 0.3f);
        }

        private void OnEliteFrenzy(EliteAffix affix)
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.EliteFrenzy, 0.5f);
        }

        private void OnFlawlessCleared()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.FlawlessClear, 0.6f); // 돌파 알림·동전이 지나간 뒤
        }

        private void OnFlameDoused()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.FlameDoused, 0.4f);
        }

        private void OnTwinCrystals()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.TwinCrystals, 0.6f); // 공명 알림·동전이 지나간 뒤
        }

        private void OnEchoMissed()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.EchoMissed, 1.0f); // 가락을 다시 들려주는 동안
        }

        private void OnChallengeWon()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.ChallengeWon, 0.6f);
        }

        private void OnElementReaction(ElementReaction reaction)
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.ElementReaction, 0.7f); // 스테이지에 한 번 (BanterRule.ShouldSpeak)
        }

        private void OnWishMade(WishOutcome outcome)
        {
            if (streamer == null || !Allowed) return;
            if (outcome == WishOutcome.Dud) Request(BanterMoment.WishDud, 0.8f); // 꽝 알림 뒤 "누구 탓"
            else if (outcome == WishOutcome.Jackpot) Request(BanterMoment.WishJackpot, 0.8f);
        }

        private void OnBountyClaimed()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.BountyClaimed, 0.5f);
        }

        private void OnBloodOffered()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.BloodOffered, 0.5f);
        }

        private void OnArrowParried(int count)
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.ArrowParried, 0.4f);
        }

        private void OnArrowPlugged()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.ArrowPlugged, 0.4f);
        }

        private void OnTrapCrush()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.TrapCrush, 0.5f);
        }

        private void OnShadowLit()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.ShadowLit, 0.4f);
        }

        private void OnWispSnuffed()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.WispSnuffed, 0.5f);
        }

        private void OnCounterHint()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.CounterHint, 0.3f);
        }

        private void OnLanternFaded()
        {
            if (streamer == null || !Allowed) return;
            Request(BanterMoment.LanternFaded, 0.6f);
        }

        private void OnCleared()
        {
            if (streamer == null || !Allowed || RunFlowRule.IsFinalStage(GameSession.Stage)) return; // 마지막 스테이지는 엔딩이 먼저
            Request(BanterMoment.StageClear, 0f);
        }

        private bool AnyMidBossAlive()
        {
            foreach (var enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
            {
                if (enemy == null || RunGold.RankOf(enemy) != EnemyRank.MidBoss) continue;
                var h = enemy.GetComponent<HealthSystem>();
                if (h != null && !h.IsDead) return true;
            }
            return false;
        }

        // 중요한 순간은 기다리던 덜 중요한 순간을 밀어낸다
        private void Request(BanterMoment moment, float delay)
        {
            if (pending.HasValue && BanterRule.Important(pending.Value) && !BanterRule.Important(moment)) return;
            pending = moment;
            pendingAt = Time.time + delay;
        }

        private void TrySpeak(BanterMoment moment)
        {
            float now = Time.time;
            if (!BanterRule.ShouldSpeak(moment, now - lastEnd, saidThisStage[(int)moment], now - lastLowHealth, Talking)) return;
            int seed = unchecked(runSalt * 31 + GameSession.Stage * 101 + (int)moment * 7 + talkCount * 13); // StageSeed는 마을에서만 채워져 판마다 섞는 값을 따로 둔다 (리뷰 LOW)
            var picked = BanterRule.Pick(moment, seed, GloomState.Causality);
            if (picked.Length == 0) return;
            saidThisStage[(int)moment] = true;
            if (moment == BanterMoment.LowHealth) lastLowHealth = now;
            talkCount++;
            lines = picked;
            lineIndex = 0;
            ShowLine();
        }

        private void ShowLine()
        {
            EnsureBubble();
            var line = lines[lineIndex];
            lineLeft = BanterRule.LineSeconds(line.Text);
            string text = $"{line.Speaker}: {line.Text}";
            label.text = text;
            label.color = line.Bel ? BelColor : AruColor;
            float width = text.Length * GlyphWidth + 0.4f;
            back.localScale = new Vector3(width, 0.46f, 1f);
            edge.localScale = new Vector3(width + 0.12f, 0.58f, 1f);
            GameAudio.PlaySfx("NpcTalk", 0.25f, 0.08f);
        }

        private void StopTalking()
        {
            if (lines != null) lastEnd = Time.time;
            lines = null;
            if (bubble != null && bubble.activeSelf) bubble.SetActive(false);
        }

        private void EnsureBubble()
        {
            if (bubble != null) return;
            bubble = new GameObject("BanterBubble");
            bubble.transform.SetParent(transform, false);
            edge = Square("Edge", OutlineColor, 30);
            back = Square("Back", BackColor, 31);
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(bubble.transform, false);
            textGo.transform.localScale = new Vector3(BubbleScale, BubbleScale, 1f);
            label = textGo.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.font = font;
            label.fontSize = 48;
            label.fontStyle = FontStyle.Bold;
            label.characterSize = 0.05f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            var renderer = textGo.GetComponent<MeshRenderer>();
            if (font != null) renderer.sharedMaterial = font.material;
            renderer.sortingOrder = 32;
            bubble.SetActive(false);
        }

        private Transform Square(string name, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(bubble.transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SolidSpriteFactory.CreateSquare();
            renderer.color = color;
            renderer.sortingOrder = order;
            return go.transform;
        }
    }
}

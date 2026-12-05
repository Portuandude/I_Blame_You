using System;
using IBlameYou.Core;
using IBlameYou.Systems;

namespace IBlameYou.UI
{
    // 마지막 스테이지(5)가 끝나는 순간 엔딩을 가른다 (EndingRule, Docs/DesignDecisionsTodo.md B1 엔딩 표·OpenDecisions E4~E7).
    // 연출·엔딩 글은 스토리가 정해진 뒤라 지금은 결과 창에 한 줄(번호·표 요약)만 보인다.
    // - 클리어 = 승리, 쓰러짐 = 패배. 마지막 스테이지 패배는 부활(인과율 +)로 세지 않는다 (E4).
    // - 라1(인과율 보통 이상 + 패배 + 핵심 NPC 생존): 핵심 NPC가 희생하고 쉼터 저장(스테이지 5 앞)에서 다시 도전. 다시 지면 NPC가 없으니 라2.
    // - 그 밖의 엔딩: 엔딩 목록에 남기고 이 슬롯의 세계 상태(부활·선악도·핵심 NPC)를 처음으로 (E7 새 게임).
    // - 핵심 NPC는 아직 없어서(NPC 서사 대기) 라1 전에는 늘 살아 있다.
    public partial class SkillHUD
    {
        private bool hasEnding;
        private EndingId ending;
        private string endingLine = ""; // 결과 창 한 줄 (정할 때 한 번 만든다)
        private Action retryFinal;      // 라1 결과 창 "다시 도전": 쉼터 저장에서 스테이지 5를 다시 (PlaytestBootstrap)

        private bool finalRetried;      // 이 판이 라1 재도전인지 (또 지면 라2 — 개발자 모드처럼 NPC 희생이 저장되지 않아도)

        public void SetRetryCallback(Action callback, bool retried = false)
        {
            retryFinal = callback;
            finalRetried = retried;
        }

        // 라1로 졌고 다시 도전할 수 있는지
        private bool FinalRetry => hasEnding && EndingRule.IsRetry(ending) && retryFinal != null;

        // 클리어(won = true)·쓰러짐 순간 한 번. 마지막 스테이지가 아니거나 기능 테스트면 아무것도 안 한다.
        private void DecideEnding(bool won)
        {
            if (hasEnding || !EndingRule.DecidesEnding(GameSession.Stage, GameSession.FeatureTest)) return;
            bool npcAlive = SaveData.KeyNpcAlive();
            ending = EndingRule.Final(SaveData.Causality(), won, SaveData.Alignment("A"), SaveData.Alignment("B"), npcAlive, finalRetried);
            hasEnding = true;

            if (EndingRule.IsRetry(ending))
            {
                SaveData.SetKeyNpcAlive(EndingRule.KeyNpcAliveAfter(ending, npcAlive)); // 핵심 NPC의 희생
                endingLine = $"<color=#ffd36b>{EndingRule.Code(ending)}</color> · {EndingRule.Summary(ending)} — 쉼터에서 다시 도전";
                return;
            }

            bool first = SaveData.RecordEnding(ending);
            SaveData.ResetWorldAfterEnding();
            int seen = EndingRule.SeenCount(SaveData.EndingsMask(GameSession.DevMode));
            endingLine = $"<color=#ffd36b>엔딩 {EndingRule.Code(ending)}</color> · {EndingRule.Summary(ending)}"
                         + (first ? " · <color=#ffd36b>처음 본 엔딩!</color>" : "")
                         + $" · 엔딩 {seen}/{EndingRule.DistinctEndingCount}";
        }
    }
}

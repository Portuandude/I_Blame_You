using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IBlameYou.Core
{
    // 씬 나누기 (I5, 2026-11-24 사람 결정 — 세부 구조는 Claude 판단, 기준 "게임 중 로딩 시간과 메모리를 가장 적게"):
    // 처음 씬(testScene)은 Boot 역할로 남고(설정·소리·온라인 세션·메뉴), 판 하나(스테이지)는 실행 중 새로 만든 씬 "Stage N"에 담는다.
    // 방은 지금처럼 코드로 만들므로 .unity 파일은 필요 없다 (SceneManager.CreateScene). 쉼터·다시 시작·도시로 나갈 때
    // 그 씬을 통째로 내리고(UnloadSceneAsync) 쓰지 않게 된 그림·소리를 해제해(Resources.UnloadUnusedAssets) 메모리에 한 스테이지 분량만 남긴다.
    //
    // 무엇이 스테이지 씬에 들어가나: BuildWorld가 Begin ~ EndBuild 사이에 만든 것 (스트리머 = 방·적·함정, 플레이어와 그 부속).
    // 카메라·배경·HUD 컴포넌트·판 도중 생기는 투사체 등은 예전처럼 Boot 씬에 남는다 (TeardownWorld가 지금처럼 치운다).
    // DontDestroyOnLoad 오브젝트(소리·업적 알림·한마디 등)는 어느 씬에서 만들어도 그대로 남는다.
    public static class StageScene
    {
        private static Scene stage;
        private static Scene previousActive;
        private static int count;

        public static bool Loaded => stage.IsValid() && stage.isLoaded;

        // 판을 만들기 직전: 새 스테이지 씬을 만들고 활성 씬으로 (이후 new GameObject가 이 씬에 생긴다).
        // 지난 판 씬이 아직 남아 있으면(정상 흐름에서는 Close가 먼저 내림) 그대로 두고 새 씬을 만든다 — 이름은 번호로 겹치지 않게.
        public static void Begin()
        {
            if (Loaded) Debug.LogWarning($"[StageScene] 지난 스테이지 씬({stage.name})을 내리지 않은 채 새 판을 만든다"); // 지금 흐름에서는 Close가 늘 먼저
            previousActive = SceneManager.GetActiveScene();
            stage = SceneManager.CreateScene($"Stage {++count}");
            SceneManager.SetActiveScene(stage);
        }

        // 판 몸통(스트리머·플레이어)을 다 만든 뒤: 활성 씬을 Boot로 되돌린다 (카메라·HUD·판 도중 생기는 것은 예전처럼 Boot에).
        public static void EndBuild()
        {
            if (previousActive.IsValid() && previousActive.isLoaded && SceneManager.GetActiveScene() == stage)
                SceneManager.SetActiveScene(previousActive);
        }

        // 판을 치울 때 (TeardownWorld 다음 프레임, 코루틴에서 `yield return StageScene.Close()`): 스테이지 씬을 내리고,
        // 다 내려간 뒤 쓰지 않는 리소스를 해제한다 (씬 오브젝트가 남아 있는 동안 해제하면 그 그림이 아직 쓰이는 것으로 보여 안 풀린다).
        // 씬이 없으면(기능 테스트 도중 오류 등) 리소스 해제만 한다.
        public static IEnumerator Close()
        {
            EndBuild();
            if (Loaded)
            {
                var scene = stage;
                stage = default;
                if (SceneManager.sceneCount > 1) // 마지막 남은 씬은 내릴 수 없다 (그럴 일은 없지만)
                {
                    var unload = SceneManager.UnloadSceneAsync(scene);
                    if (unload != null) yield return unload;
                }
            }

            yield return Resources.UnloadUnusedAssets();
        }
    }
}

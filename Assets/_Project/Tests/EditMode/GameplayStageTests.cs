using System.Collections; // Unity 씬 및 플레이 모드 테스트
using NUnit.Framework; // 스테이지 상태와 화면 검증
using ProjectP.Core; // 전역 씬 이동과 세션 전달
using ProjectP.Data; // 스테이지와 파티 데이터
using ProjectP.Gameplay.Battle; // 실제 전투 결과 유형
using ProjectP.Gameplay.Puzzle; // Gameplay 공통 보드
using ProjectP.Gameplay.Stage; // 스테이지 관리자와 상태 화면
using TMPro; // 실제 Gameplay 제목 표시
using UnityEditor.SceneManagement; // 테스트 시작 씬 선택
using UnityEngine; // 씬 화면 오브젝트
using UnityEngine.SceneManagement; // Gameplay 씬 유지 여부
using UnityEngine.TestTools; // Unity Play 전환
using UnityEngine.UI; // 실제 보상·재도전 버튼

namespace ProjectP.Tests.EditMode // 스테이지 화면 검증 영역
{ // 스테이지 테스트 시작
    public sealed class GameplayStageTests // 스테이지 상태와 공통 HUD 검증
    { // 스테이지 테스트 클래스 시작
        [Test] // 일반·패배·종료 전환과 세션 상태 검증
        public void Stage_OnlyTransitionsFromValidStatesAndRetainsEntryHpOnDefeat() // 한 스테이지 세션의 반복 전투
        { // 세션 상태 규칙 검사 시작
            var session = SampleSession(); // 실제 씬과 동일한 스테이지 사본
            var stage = new StageManager(session); // 세션에서 상태를 관리하는 공통 진입점
            Assert.AreEqual(GameplayState.Exploration, stage.State); // 새 스테이지는 이동 상태
            Assert.IsFalse(stage.TryRetryBattle()); // 패배 전에는 재도전 불가
            Assert.IsFalse(stage.TryContinueExploration()); // 보상 확인은 보상 상태에서만 가능
            Assert.IsTrue(stage.TryEnterBattle()); // 이동 중 전투 진입
            Assert.IsFalse(stage.TryEnterBattle()); // 전투 이중 진입 방지
            Assert.IsFalse(stage.TryFinishBattle(BattleOutcome.InProgress, 0)); // 아직 전투 중인 결과 무시
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Defeat, 0)); // 패배 상태로 전환
            Assert.AreEqual(GameplayState.Defeat, session.gameplayState); // 세션에 표시 상태 반영
            Assert.AreEqual(87, session.mainCurrentHp); // 패배한 시도의 체력을 세션에 덮어쓰지 않음
            Assert.IsTrue(stage.TryRetryBattle()); // 같은 방의 전투 상태로 돌아가기
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Victory, 51)); // 재도전 성공과 전투 결과 처리
            Assert.AreEqual(51, session.mainCurrentHp); // 승리한 시도의 최종 체력 유지
            Assert.AreEqual(GameplayState.Reward, stage.State); // 이동 전 보상 상태
            Assert.IsFalse(stage.TryFinishBattle(BattleOutcome.Victory, 20)); // 전투 완료 신호 중복 처리 차단
            Assert.IsTrue(stage.TryContinueExploration()); // 방 이동 상태로 복귀
            Assert.IsTrue(stage.TryEnterBattle()); // 다음 방 전투 진입
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Victory, 25)); // 종료 조건을 만족한 방의 전투 결과
            Assert.IsTrue(stage.TryCompleteStage()); // 보상에서 스테이지 종료 확정
            Assert.AreEqual(GameplayState.Cleared, stage.State); // 스테이지 종료 패널 상태
            Assert.IsFalse(stage.TryContinueExploration()); // 종료 후 같은 스테이지 이동 불가
        } // 세션 상태 규칙 검사 끝

        [UnityTest] // 실제 Gameplay 씬의 위치와 상태 전환 검증
        public IEnumerator Gameplay_ConsumesPendingSessionAndReusesHudAcrossStates() // 같은 보드와 체력·스킬 슬롯을 유지하는 씬
        { // Gameplay 씬 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 게임과 동일한 Boot 진입
            yield return new EnterPlayMode(); // 실제 서비스와 씬 초기화
            var deadline = Time.realtimeSinceStartup + 20f; // 씬 초기화 제한
            while ((!GameServices.IsReady || GameServices.Scenes.IsLoading || SceneManager.GetActiveScene().name != SceneNames.Title) && Time.realtimeSinceStartup < deadline) yield return null; // 타이틀의 정상 서비스 대기
            Assert.IsTrue(GameServices.IsReady); // 씬 이동에 필요한 전역 서비스 준비
            var session = SampleSession(); // MainHub에서 넘길 때와 같은 진입 데이터
            GameServices.Game.SetPendingSession(session); // 씬 간 전달 슬롯에 1회 등록
            Assert.IsTrue(GameServices.Scenes.Load(SceneNames.Gameplay)); // 실제 Gameplay 씬 전환
            deadline = Time.realtimeSinceStartup + 20f; // Gameplay가 열릴 때까지 대기 제한
            while ((SceneManager.GetActiveScene().name != SceneNames.Gameplay || GameServices.Scenes.IsLoading) && Time.realtimeSinceStartup < deadline) yield return null; // 부트와 씬 전환 완료 대기
            yield return null; // 컨트롤러와 보드의 Start 초기화 프레임
            var hud = Object.FindFirstObjectByType<GameplayUIController>(); // 실제 조립된 Gameplay HUD
            Assert.IsNotNull(hud); // 테스트 전용 화면과 구분된 정식 씬 확인
            Assert.AreSame(session, hud.Stage.Session); // 넘긴 정확한 세션을 씬이 취급
            Assert.IsFalse(GameServices.Game.HasPendingSession); // 전역 매니저의 전달 슬롯 비우기
            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 실제 배치된 6×12 공통 보드
            Assert.IsNotNull(puzzle.Board); // 이동 상태에서도 보드 표시 유지
            Assert.AreEqual((6, 12), (puzzle.Board.Rows, puzzle.Board.Columns)); // 규칙의 게임 보드 크기
            Assert.IsFalse(puzzle.CanAct); // 이동 중에는 보석 조작 잠금
            var health = GameObject.Find("GameplayHealth").GetComponent<TMP_Text>(); // 공통 캐릭터 체력 요소
            var skills = GameObject.Find("GameplaySkills"); // 정식 공통 스킬 슬롯 영역
            var board = puzzle.Board; // 상태 전환 전 보드 인스턴스
            Assert.AreEqual(4, skills.GetComponentsInChildren<Button>().Length); // 공통 화면에 네 대표 스킬 자리
            var sceneHandle = SceneManager.GetActiveScene().handle; // 씬 재로드 감지 기준
            Assert.IsTrue(hud.Stage.TryEnterBattle()); // 같은 씬 안에서 전투 상태로 변경
            Assert.IsTrue(GameObject.Find("GameplayBattle") != null); // 실제 전투 상황 패널 표시
            Assert.IsTrue(hud.Stage.TryFinishBattle(BattleOutcome.Defeat, 0)); // 실제 패배 화면 활성
            GameObject.Find("GameplayRetry").GetComponent<Button>().onClick.Invoke(); // 재도전 버튼으로 같은 방 전투
            Assert.AreEqual(GameplayState.Battle, hud.Stage.State); // 상태 전환으로 재진입
            Assert.IsTrue(hud.Stage.TryFinishBattle(BattleOutcome.Victory, 51)); // 실제 보상 패널 활성
            Assert.That(health.text, Does.Contain("51")); // 승리 후 세션 체력이 공통 HUD에 반영
            GameObject.Find("GameplayRewardContinue").GetComponent<Button>().onClick.Invoke(); // 다음 이동으로 이어지는 버튼
            Assert.IsTrue(GameObject.Find("GameplayExploration") != null); // 처음 사용한 이동 상황 패널
            Assert.AreSame(board, puzzle.Board); // 장면 상태에서 공통 보드 유지
            Assert.AreSame(skills, GameObject.Find("GameplaySkills")); // 상태 전환 시 스킬 위치 유지
            Assert.AreEqual(sceneHandle, SceneManager.GetActiveScene().handle); // 씬 전환 없이 동일 인스턴스 유지
            yield return new ExitPlayMode(); // 실제 씬 검증 종료
        } // Gameplay 씬 검사 끝

        private static SessionData SampleSession() // 공통 HUD와 전투 상태 검증용 세션
        { // 진입 사본 구성 시작
            return new SessionData // 실제 씬에서 수신할 기본 세션
            { // 스테이지 진입 데이터 시작
                stageId = "STAGE_TEST", // 검증할 스테이지 식별자
                mainCurrentHp = 87, // 입장 시 메인 체력
                party = new PartySnapshot { main = new CharacterSnapshot { characterId = "CH001", maxHp = 100 } } // 실제 HUD에 표시할 캐릭터 스탯
            }; // 스테이지 진입 데이터 끝
        } // 진입 사본 구성 끝
    } // 스테이지 테스트 클래스 끝
} // 스테이지 테스트 끝

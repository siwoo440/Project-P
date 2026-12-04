using System.Collections; // Unity 씬 및 플레이 모드 테스트
using System.Collections.Generic; // 실제 맵에서 전투까지의 이동 기록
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
            Assert.AreEqual(GameplayStateType.Exploration, stage.State); // 새 스테이지는 이동 상태
            Assert.IsFalse(stage.TryRetryBattle()); // 패배 전에는 재도전 불가
            Assert.IsFalse(stage.TryContinueExploration()); // 보상 확인은 보상 상태에서만 가능
            Assert.IsTrue(stage.TryEnterBattle()); // 이동 중 전투 진입
            Assert.IsFalse(stage.TryEnterBattle()); // 전투 이중 진입 방지
            Assert.IsFalse(stage.TryFinishBattle(BattleOutcome.InProgress, 0)); // 아직 전투 중인 결과 무시
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Defeat, 0)); // 패배 상태로 전환
            Assert.AreEqual(GameplayStateType.Defeat, session.gameplayState); // 세션에 표시 상태 반영
            Assert.AreEqual(87, session.mainCurrentHp); // 패배한 시도의 체력을 세션에 덮어쓰지 않음
            Assert.IsTrue(stage.TryRetryBattle()); // 같은 방의 전투 상태로 돌아가기
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Victory, 51)); // 재도전 성공과 전투 결과 처리
            Assert.AreEqual(51, session.mainCurrentHp); // 승리한 시도의 최종 체력 유지
            Assert.AreEqual(GameplayStateType.Reward, stage.State); // 이동 전 보상 상태
            Assert.IsFalse(stage.TryFinishBattle(BattleOutcome.Victory, 20)); // 전투 완료 신호 중복 처리 차단
            Assert.IsTrue(stage.TryContinueExploration()); // 방 이동 상태로 복귀
            Assert.IsTrue(stage.TryEnterBattle()); // 다음 방 전투 진입
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Victory, 25)); // 종료 조건을 만족한 방의 전투 결과
            Assert.IsTrue(stage.TryCompleteStage()); // 보상에서 스테이지 종료 확정
            Assert.AreEqual(GameplayStateType.Cleared, stage.State); // 스테이지 종료 패널 상태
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
            session.stageId = "STAGE_PROTO_01"; // 에셋에 정의된 방 풀이 있는 실제 검증 스테이지
            session.runSeed = 17; // 재현 가능한 검증용 맵 배치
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
            Assert.That(session.map.rooms.Count, Is.InRange(6, 8)); // 정식 씬에서 생성한 전체 방의 수
            MoveThroughHudToBattle(hud.Stage); // 실제 표시된 연결 방향을 클릭해 전투 진입
            Assert.IsTrue(GameObject.Find("GameplayBattle") != null); // 실제 전투 상황 패널 표시
            Assert.IsTrue(hud.Stage.TryFinishBattle(BattleOutcome.Defeat, 0)); // 실제 패배 화면 활성
            GameObject.Find("GameplayRetry").GetComponent<Button>().onClick.Invoke(); // 재도전 버튼으로 같은 방 전투
            Assert.AreEqual(GameplayStateType.Battle, hud.Stage.State); // 상태 전환으로 재진입
            Assert.IsTrue(hud.Stage.TryFinishBattle(BattleOutcome.Victory, 51)); // 실제 보상 패널 활성
            Assert.That(health.text, Does.Contain("51")); // 승리 후 세션 체력이 공통 HUD에 반영
            GameObject.Find("GameplayRewardContinue").GetComponent<Button>().onClick.Invoke(); // 다음 이동으로 이어지는 버튼
            Assert.IsTrue(GameObject.Find("GameplayExploration") != null); // 처음 사용한 이동 상황 패널
            Assert.AreEqual(RoomType.Empty, hud.Stage.Rooms.Current.VisibleType); // 클리어한 실제 방이 빈 상태
            Assert.AreSame(board, puzzle.Board); // 장면 상태에서 공통 보드 유지
            Assert.AreSame(skills, GameObject.Find("GameplaySkills")); // 상태 전환 시 스킬 위치 유지
            Assert.AreEqual(sceneHandle, SceneManager.GetActiveScene().handle); // 씬 전환 없이 동일 인스턴스 유지
            yield return new ExitPlayMode(); // 실제 씬 검증 종료
        } // Gameplay 씬 검사 끝

        private static void MoveThroughHudToBattle(StageManager stage) // 입구부터 최초 전투 방향을 실제 버튼으로 선택
        { // 실제 전투 경로 찾기 시작
            var queue = new Queue<int>(); // 연결로 방문할 방 후보
            var from = new Dictionary<int, int> { [0] = -1 }; // 입구와 경로의 이전 방 추적
            queue.Enqueue(0); // 입구에서 탐색 시작
            var battle = -1; // 아직 발견하지 않은 전투 방
            while (queue.Count > 0 && battle < 0) // 전투를 찾기 전 연결된 방 탐색
            { // 현재 방의 연결 검사 시작
                var id = queue.Dequeue(); // 이번에 확인할 방
                var room = stage.Rooms.GetRoom(id); // 실제 지도에 있는 방
                if (room.IsBattle) battle = id; // 가장 가까운 전투 방 선택
                foreach (var neighbor in room.connectedRoomIds) // 현재 방에 이어진 후보
                { // 아직 방문하지 않은 길 기록 시작
                    if (from.ContainsKey(neighbor)) continue; // 이전에 확인한 방 제외
                    from.Add(neighbor, id); // 실제 버튼 클릭에 사용할 경로 연결
                    queue.Enqueue(neighbor); // 다음 탐색 후보에 추가
                } // 아직 방문하지 않은 길 기록 끝
            } // 현재 방의 연결 검사 끝

            Assert.That(battle, Is.GreaterThan(0)); // 실제 맵에 도달 가능한 전투 방 확인
            var path = new Stack<int>(); // 첫 이동부터의 방 순서
            for (var id = battle; id != 0; id = from[id]) path.Push(id); // 목표에서 입구까지 역으로 따라가기
            foreach (var destination in path) // 입구에서 전투까지 실제 UI 이동
            { // 다음 연결 방 선택 시작
                var slot = new List<int>(stage.Rooms.Connections).IndexOf(destination); // 현재 방의 연결된 방향 번호
                Assert.That(slot, Is.GreaterThanOrEqualTo(0)); // 화면에 유효한 방향인지 확인
                var button = GameObject.Find($"GameplayMove{slot + 1}").GetComponent<Button>(); // 정식 Gameplay 이동 버튼
                Assert.IsTrue(button.interactable); // 유효한 연결 방향만 표시되는지 확인
                button.onClick.Invoke(); // 씬의 실제 이동 입력 사용
                Assert.AreEqual(destination, stage.Session.currentRoomIndex); // 선택한 방으로 들어갔는지 확인
            } // 다음 연결 방 선택 끝
        } // 실제 전투 경로 찾기 끝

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

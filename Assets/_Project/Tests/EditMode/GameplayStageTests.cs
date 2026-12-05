using System.Collections; // Unity 씬 및 플레이 모드 테스트
using System.Collections.Generic; // 실제 맵에서 전투까지의 이동 기록
using System.IO; // 격리된 테스트 저장 파일 확인
using NUnit.Framework; // 스테이지 상태와 화면 검증
using ProjectP.Core; // 전역 씬 이동과 세션 전달
using ProjectP.Data; // 스테이지와 파티 데이터
using ProjectP.Gameplay.Battle; // 실제 전투 결과 유형
using ProjectP.Gameplay.Puzzle; // Gameplay 공통 보드
using ProjectP.Gameplay.Stage; // 스테이지 관리자와 상태 화면
using TMPro; // 실제 Gameplay 제목 표시
using UnityEditor; // 플레이 모드 재로딩에 유지할 테스트 경로
using UnityEditor.SceneManagement; // 테스트 시작 씬 선택
using UnityEngine; // 씬 화면 오브젝트
using UnityEngine.InputSystem; // 실제 키보드 단축키 입력
using UnityEngine.InputSystem.LowLevel; // F5 누름과 뗌 상태 이벤트
using UnityEngine.SceneManagement; // Gameplay 씬 유지 여부
using UnityEngine.TestTools; // Unity Play 전환
using UnityEngine.UI; // 실제 보상·재도전 버튼

namespace ProjectP.Tests.EditMode // 스테이지 화면 검증 영역
{ // 스테이지 테스트 시작
    public sealed class GameplayStageTests // 스테이지 상태와 공통 HUD 검증
    { // 스테이지 테스트 클래스 시작
        private const string SaveDirectoryKey = "ProjectP.GameplayStageTests.SaveDirectory"; // 개별 테스트의 임시 프로필 위치

        [TearDown] // 성공과 실패 이후 임시 프로필 정리
        public void RemoveTestProfile() // 이번 테스트가 만든 저장과 백업만 제거
        { // 임시 프로필 정리 시작
            var directory = SessionState.GetString(SaveDirectoryKey, ""); // 플레이 모드 사이에 유지된 프로필 경로
            if (string.IsNullOrEmpty(directory)) return; // 파일을 쓰지 않은 테스트 제외
            SessionState.EraseString(SaveDirectoryKey); // 다음 테스트와 임시 경로 분리
            foreach (var name in new[] { "save.json", "save.json.bak", "save.json.tmp", "settings.json", "settings.json.bak", "settings.json.tmp" }) // 테스트 소유 파일 목록
                File.Delete(Path.Combine(directory, name)); // 테스트 프로필의 지정 파일만 삭제
            if (Directory.Exists(directory)) Directory.Delete(directory); // 비어 있는 임시 프로필만 제거
        } // 임시 프로필 정리 끝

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
            Assert.IsFalse(stage.CanCompleteStage); // 실제 목표 방 전투 전에는 정산 불가
        } // 세션 상태 규칙 검사 끝

        [UnityTest] // 실제 Gameplay 씬의 위치와 상태 전환 검증
        public IEnumerator Gameplay_ConsumesPendingSessionAndReusesHudAcrossStates() // 같은 보드와 체력·스킬 슬롯을 유지하는 씬
        { // Gameplay 씬 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 게임과 동일한 Boot 진입
            yield return new EnterPlayMode(); // 실제 서비스와 씬 초기화
            var deadline = Time.realtimeSinceStartup + 20f; // 씬 초기화 제한
            while ((!GameServices.IsReady || GameServices.Scenes.IsLoading || SceneManager.GetActiveScene().name != SceneNames.Title) && Time.realtimeSinceStartup < deadline) yield return null; // 타이틀의 정상 서비스 대기
            Assert.IsTrue(GameServices.IsReady); // 씬 이동에 필요한 전역 서비스 준비
            InitializeIsolatedProfile(); // 실제 UI 쓰기를 격리된 저장 디렉터리에 연결
            var defaults = new SaveData(); // 테스트용 시작 진행 데이터
            CharacterRoster.AddStartingCharacters(defaults, GameServices.Data.Database.Characters); // 프로토타입 입장에 사용할 저장 형식의 기본 보유 목록
            var mage = defaults.characters.Find(character => character.characterId == "CH005"); // 상세 화면에서 확인할 마법형 캐릭터
            mage.level = 4; // 기본 능력치와 다른 현재 능력치 검증용 레벨
            mage.exp = 42; // 현재 경험치와 다음 레벨 요구량 검증
            GameServices.Save.Data.characters = defaults.characters; // 현재 테스트 인스턴스의 캐릭터 성장만 초기화
            GameServices.Save.Data.unlockedCharacterIds = defaults.unlockedCharacterIds; // 현재 테스트 인스턴스의 해금 정보만 초기화
            GameServices.Save.Data.permanentCurrency = 125; // 홈에서 확인할 성장 재화
            GameServices.Save.Data.clearedStageIds = new List<string> { "STAGE_PROTO_01" }; // 홈에서 확인할 완료 스테이지
            GameServices.Save.Data.hasSuspendedSession = false; // 미저장 도전의 이어하기 버튼 검증
            GameServices.Save.Data.hubPartyIds = defaults.hubPartyIds; // 이번 테스트의 초기 편성을 빈 저장으로 지정
            Assert.IsTrue(GameServices.Scenes.Load(SceneNames.MainHub)); // 저장 파일 변경 없이 정식 허브 진입
            deadline = Time.realtimeSinceStartup + 20f; // 허브 진입 대기 제한
            while ((SceneManager.GetActiveScene().name != SceneNames.MainHub || GameServices.Scenes.IsLoading) && Time.realtimeSinceStartup < deadline) yield return null; // 실제 MainHub 씬과 서비스 대기
            yield return null; // 허브 입장 버튼 Start 초기화 프레임
            VerifyMainHubPanels(); // 동일한 허브 씬의 진행 정보와 패널 전환 검증
            EnterStageFromCatalog(); // 정식 스테이지 선택과 편성 확인을 거쳐 입장
            deadline = Time.realtimeSinceStartup + 20f; // Gameplay가 열릴 때까지 대기 제한
            while ((SceneManager.GetActiveScene().name != SceneNames.Gameplay || GameServices.Scenes.IsLoading) && Time.realtimeSinceStartup < deadline) yield return null; // 부트와 씬 전환 완료 대기
            yield return null; // 컨트롤러와 보드의 Start 초기화 프레임
            var hud = Object.FindFirstObjectByType<GameplayUIController>(); // 실제 조립된 Gameplay HUD
            Assert.IsNotNull(hud); // 테스트 전용 화면과 구분된 정식 씬 확인
            Assert.IsNull(GameObject.Find("SettingsPanel"), "Gameplay 첫 화면에 설정 창이 열리면 안 됩니다."); // 공통 UI가 실제 조작을 가리지 않는지 검증
            var session = hud.Stage.Session; // 실제 허브가 만든 스테이지 세션
            Assert.AreEqual("STAGE_PROTO_01", session.stageId); // 선택한 테스트 스테이지의 식별자
            Assert.AreEqual(3, session.party.passives.Count); // 실제로 편성한 패시브 캐릭터 수
            Assert.AreEqual("CH006", session.party.passives[0].characterId); // 허브에서 확정한 변경을 Gameplay로 전달
            Assert.AreEqual("SKILL_CH006_01", session.party.passives[0].skillId); // 지정 캐릭터의 실제 대표 스킬 전달
            var magePortrait = GameObject.Find("GameplaySkill2").transform.Find("Portrait").GetComponent<Image>(); // 탐험에서 마법 공격과 함께 나타나는 초상
            Assert.IsTrue(magePortrait.enabled); // 실제 스킬 슬롯에 초상 표시
            Assert.AreEqual("CH006_Portrait", magePortrait.sprite.name); // 선택한 CH006의 기존 초상 그림
            Assert.That(session.mainCurrentHp, Is.GreaterThan(87)); // 편성 최대 체력으로 정상 진입
            session.mainCurrentHp = 87; // 이 테스트에서 패배를 재현할 메인 진입 체력
            Assert.IsFalse(GameServices.Game.HasPendingSession); // 전역 매니저의 전달 슬롯 비우기
            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 실제 배치된 6×12 공통 보드
            Assert.IsNotNull(puzzle.Board); // 이동 상태에서도 보드 표시 유지
            Assert.AreEqual((6, 12), (puzzle.Board.Rows, puzzle.Board.Columns)); // 규칙의 게임 보드 크기
            Assert.IsFalse(puzzle.CanAct); // 이동 중에는 보석 조작 잠금
            var health = GameObject.Find("GameplayHealth").GetComponent<TMP_Text>(); // 공통 캐릭터 체력 요소
            var skills = GameObject.Find("GameplaySkills"); // 정식 공통 스킬 슬롯 영역
            var boardView = GameObject.Find("Board"); // 상태 전환 전 보드 HUD 인스턴스
            Assert.AreEqual(4, skills.GetComponentsInChildren<Button>().Length); // 공통 화면에 네 대표 스킬 자리
            Assert.AreEqual(0.90f, boardView.transform.parent.localScale.x, 0.001f); // 시안 크기의 보드와 입력 영역
            var mainPortrait = GameObject.Find("MainPortrait").GetComponent<Image>(); // 왼쪽에 표시한 실제 메인 초상화
            Assert.AreSame(GameServices.Data.Database.GetCharacter(session.party.main.characterId).Portrait, mainPortrait.sprite); // 편성 원본과 실제로 같은 초상화
            Assert.IsNotNull(mainPortrait.sprite); // 첫 메인 캐릭터의 생성한 초상화
            Assert.IsFalse(health.text.Contains(session.party.main.characterId)); // 체력 영역에 내부 캐릭터 ID 제거
            Assert.IsNull(GameObject.Find("GameplayHeader").GetComponent<Image>()); // 상단 진행 정보에는 배경 패널 생략
            var gearButton = GameObject.Find("GameplaySettings"); // 정사각형 톱니바퀴 설정
            var gearSize = ((RectTransform)gearButton.transform).sizeDelta; // 실제 버튼 클릭 영역 크기
            Assert.AreEqual(gearSize.x, gearSize.y); // 가로와 세로가 동일한 설정 버튼
            Assert.IsNotNull(gearButton.transform.Find("SettingsGear").GetComponent<Image>().sprite); // 톱니바퀴 스프라이트 연결
            var sceneHandle = SceneManager.GetActiveScene().handle; // 씬 재로드 감지 기준
            Assert.That(session.map.rooms.Count, Is.InRange(6, 8)); // 정식 씬에서 생성한 전체 방의 수
            MoveThroughHudToBattle(hud.Stage); // 실제 표시된 연결 방향을 클릭해 전투 진입
            if (session.currentRoomIndex == session.map.goalRoomId) session.map.goalRoomId = 0; // 이 테스트는 목표 종료와 별개인 일반 전투 보상 확인
            Assert.IsTrue(GameObject.Find("GameplayBattle") != null); // 실제 전투 상황 패널 표시
            Assert.IsTrue(puzzle.CanAct); // 전투에서 실제 보석 입력 가능
            Assert.AreEqual(6, puzzle.BaseActionPoints); // 첫 플레이에서 쓰는 기본 행동력
            Assert.AreEqual(7, puzzle.ActionPointLimit); // 대표 파티의 시작 행동력 보너스 적용
            Assert.AreEqual(hud.Stage.Rooms.Current.enemyIds.Count, Object.FindObjectsByType<EnemyHudView>(FindObjectsSortMode.None).Length); // 방 데이터의 적 실제 배치
            var enemySlot = GameObject.Find($"EnemySlot{hud.Stage.Rooms.Current.enemyIds.Count}"); // 현재 방의 마지막 적 카드
            var enemyButton = enemySlot.GetComponent<Button>(); // 실제 공격 대상 클릭 영역
            var enemyHp = enemySlot.transform.Find("HpLabel").GetComponent<TMP_Text>(); // 공격 대상의 실제 체력 표시
            var openingEnemyHp = enemyHp.text; // 대표 스킬 사용 전 체력
            enemyButton.onClick.Invoke(); // 카드 클릭으로 공격 대상 지정
            var mainSkill = GameObject.Find("GameplaySkill1").GetComponent<Button>(); // 공통 HUD의 메인 대표 스킬
            for (var slot = 0; slot < 4; slot++) // 현재 편성에 포함된 네 스킬 슬롯
            { // 스킬 슬롯의 이미지 검증 시작
                var skillButton = GameObject.Find($"GameplaySkill{slot + 1}").transform; // 실제로 클릭하는 편성 스킬
                var character = slot == 0 ? session.party.main : session.party.passives[slot - 1]; // 슬롯에 표시할 파티원 원본
                var expected = GameServices.Data.Database.GetCharacter(character.characterId).Portrait; // 해당 캐릭터의 연결된 초상화
                var portrait = skillButton.Find("Portrait").GetComponent<Image>().sprite; // 현재 슬롯의 실제 초상화
                Assert.IsNotNull(portrait); // 빈 초상 대신 실제 이미지 표시
                if (expected != null) Assert.AreSame(expected, portrait); // 편성이 바뀌어도 올바른 인물 표시
                Assert.IsNotNull(skillButton.Find("SkillIcon").GetComponent<Image>().sprite); // 대표 스킬 효과 아이콘 표시
                Assert.IsFalse(skillButton.GetComponentInChildren<TMP_Text>().text.Contains(character.characterId)); // 슬롯 문구에 내부 캐릭터 ID 제거
            } // 스킬 슬롯의 이미지 검증 끝
            Assert.IsTrue(mainSkill.interactable); // 방 전투에서 첫 스킬 사용 가능
            mainSkill.onClick.Invoke(); // 선택한 대상에게 대표 스킬 사용
            Assert.AreNotEqual(openingEnemyHp, enemyHp.text); // 공통 HUD의 실제 공격 피해
            Assert.IsFalse(GameObject.Find("GameplaySkill2").GetComponent<Button>().interactable); // 같은 턴의 파티 스킬 잠금
            WaitThroughEnemyTurns(hud.Stage); // 실제 적 공격만으로 메인 체력 소진
            Assert.AreEqual(GameplayStateType.Defeat, hud.Stage.State); // 전투 결과 자동 반영
            Assert.That(health.text, Does.Contain("HP 0 /")); // 패배 상태의 메인 체력 표시
            Assert.AreEqual(87, session.mainCurrentHp); // 실제 진입 체력은 세션에 보존
            var failedSeed = puzzle.Seed; // 패배한 시도의 실제 보드 시드
            GameObject.Find("GameplayRetry").GetComponent<Button>().onClick.Invoke(); // 재도전 버튼으로 같은 방 전투
            Assert.AreEqual(GameplayStateType.Battle, hud.Stage.State); // 상태 전환으로 재진입
            Assert.AreNotEqual(failedSeed, puzzle.Seed); // 재도전 때 같은 방의 새 보드
            Assert.That(health.text, Does.Contain("HP 87 /")); // 재도전 시 방 진입 체력 복구
            FinishWithRealGemPath(puzzle); // 결정적인 보석 세 개로 실제 전투 완료 재현
            Assert.AreEqual(GameplayStateType.Battle, hud.Stage.State); // 낙하·보충까지 보상 진입 대기
            deadline = Time.realtimeSinceStartup + 10f; // 실제 보드 처리 대기 제한
            while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) yield return null; // 낙하와 리필을 마치는 프레임
            Assert.AreEqual(GameplayStateType.Reward, hud.Stage.State); // 게임 규칙으로 승리한 뒤 자동 보상 전환
            Assert.That(GameObject.Find("GameplayRewardInfo").GetComponent<TMP_Text>().text, Does.Contain("+30")); // 실제 지급한 일반 전투 임시 재화 화면
            Assert.AreEqual(30, session.tempCurrency); // 일반 전투 보상 즉시 적립
            Assert.That(session.mainCurrentHp, Is.GreaterThan(87)); // 마지막 적 처치 이후의 회복 보석도 적용
            Assert.That(health.text, Does.Contain($"HP {session.mainCurrentHp} /")); // 세션의 최종 체력 표시
            GameObject.Find("GameplayRewardContinue").GetComponent<Button>().onClick.Invoke(); // 다음 이동으로 이어지는 버튼
            Assert.IsTrue(GameObject.Find("GameplayExploration") != null); // 처음 사용한 이동 상황 패널
            Assert.AreEqual(RoomType.Empty, hud.Stage.Rooms.Current.VisibleType); // 클리어한 실제 방이 빈 상태
            Assert.AreSame(boardView, GameObject.Find("Board")); // 새 보드 상태에도 화면 위치와 부품 유지
            Assert.AreSame(skills, GameObject.Find("GameplaySkills")); // 상태 전환 시 스킬 위치 유지
            Assert.AreEqual(sceneHandle, SceneManager.GetActiveScene().handle); // 씬 전환 없이 동일 인스턴스 유지
            var next = hud.Stage.Rooms.Connections[0]; // 클리어한 빈 방에서 연결된 다음 방
            ClickRoom(hud.Stage, next); // 보상 확인 후 다음 방의 실제 화살표 누르기
            Assert.AreEqual(next, session.currentRoomIndex); // 선택한 연결 방으로 이동 완료
            yield return new ExitPlayMode(); // 실제 씬 검증 종료
        } // Gameplay 씬 검사 끝

        [UnityTest] // 실제 자동 저장으로 전투와 빈 방을 이어하기
        public IEnumerator Gameplay_ResumesBattleWithNewBoardAndKeepsClearedRoomEmpty() // 저장에서 실제 Title과 MainHub를 거치는 재개
        { // 중단 도전의 화면 복원 확인 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 실제 정식 초기화 진입
            yield return new EnterPlayMode(); // 전역 데이터와 저장 서비스 시작
            yield return WaitForScene(SceneNames.Title); // 게임과 같은 타이틀 대기
            InitializeIsolatedProfile(); // 이어하기용 테스트 프로필 생성
            GameServices.Save.Data.hubPartyIds = new List<string> { "CH001", "CH006", "CH009", "CH013" }; // 실제 확인 창에 표시할 기본 편성
            GameServices.Save.Data.clearedStageIds.Add("STAGE_PROTO_01"); // 재도전을 고르는 완료 상태
            Assert.IsTrue(GameServices.Scenes.Load(SceneNames.MainHub)); // 정식 허브 입장
            yield return WaitForScene(SceneNames.MainHub); // 실제 메뉴와 스테이지 선택 대기
            EnterStageFromCatalog(); // 스테이지를 골라 새 도전 자동 저장
            yield return WaitForScene(SceneNames.Gameplay); // 새 Gameplay 초기화
            var hud = Object.FindFirstObjectByType<GameplayUIController>(); // 실제 세션을 소유한 화면
            var stage = hud.Stage; // 첫 도전의 세션 확인
            var initial = ReadTestSave(); // 입장 확정 시 기록한 파일
            Assert.IsTrue(initial.hasSuspendedSession); // 새 도전의 자동 저장 표시
            Assert.AreEqual(stage.Session.runSeed, initial.suspendedSession.runSeed); // 맵과 도전에 사용한 실제 시드 저장
            stage.Session.map.goalRoomId = 0; // 일반 전투를 클리어한 빈 방 복원 검사
            stage.Session.mainCurrentHp = 87; // 방 전투 진입의 실제 기준 체력
            MoveThroughHudToBattle(stage); // 실제 방향 버튼으로 전투 방 진입 및 저장
            var checkpoint = ReadTestSave(); // 처음 입장한 조우와 보드 시도 저장
            Assert.IsNotNull(checkpoint.suspendedSession, $"방 자동 저장 사본 · 파일={checkpoint.hasSuspendedSession} · 메모리={GameServices.Save.Data.hasSuspendedSession} · 상태={stage.State}"); // 디스크와 실제 서비스의 재개 데이터 비교
            var saved = checkpoint.suspendedSession; // 이어서 복원할 방과 보드 시도
            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 저장 당시 사용한 실제 보드
            Assert.IsNotNull(puzzle, "자동 저장한 전투의 실제 퍼즐 보드"); // 전투 도착 후 보드가 활성 상태인지 확인
            var firstSeed = puzzle.Seed; // 기존 전투 보드 시드
            var room = saved.currentRoomIndex; // 다시 돌아올 전투 방
            Assert.AreEqual((GameplayStateType.Battle, 87), (saved.gameplayState, saved.mainCurrentHp)); // 전투 진입 직전 상태 파일 확인
            var skill = GameObject.Find("GameplaySkill1"); // 실제로 표시할 전투 중 메인 스킬
            Assert.IsNotNull(skill, "자동 저장 뒤 활성 대표 스킬 버튼"); // 동일 씬에서 이어진 버튼 참조 확인
            skill.GetComponent<Button>().onClick.Invoke(); // 전투 중간의 대표 스킬 사용
            Assert.That(ReadTestSave().suspendedSession.mainCurrentHp, Is.EqualTo(87)); // 전투 효과와 중간 보드가 저장 원본을 바꾸지 않는지 검사

            yield return ResumeFromDisk(); // Title에서 실제 저장을 다시 읽고 허브 이어하기 클릭
            hud = Object.FindFirstObjectByType<GameplayUIController>(); // 저장에서 복원한 실제 Gameplay
            stage = hud.Stage; // 기존 도전의 현재 전투
            puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 이어하기에서 실제 생성한 보드
            Assert.AreEqual(GameplayStateType.Battle, stage.State); // 동일 조우의 전투 복원
            Assert.AreEqual(room, stage.Session.currentRoomIndex); // 같은 맵 위치에서 재개
            Assert.AreEqual(1, stage.CurrentBattle.number); // 새 적 재등장 판정 없이 같은 조우 유지
            Assert.AreEqual(2, stage.CurrentBattle.boardAttempts); // 저장된 것보다 다음 시도로 진입
            Assert.AreNotEqual(firstSeed, puzzle.Seed); // 전투 이어하기가 새 보드를 사용
            Assert.That(GameObject.Find("GameplayHealth").GetComponent<TMP_Text>().text, Does.Contain("HP 87 /")); // 방 진입 체력 복원
            FinishWithRealGemPath(puzzle); // 실제 공격·회복·낙하로 전투 클리어
            var deadline = Time.realtimeSinceStartup + 10f; // 최종 보상 상태 전환 대기 범위
            while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) yield return null; // 보석 제거·낙하·보충 완료 대기
            Assert.AreEqual(GameplayStateType.Reward, stage.State); // 승리 이후 보상 화면 표시
            var rewarded = ReadTestSave().suspendedSession; // 보상 결과가 기록된 자동 저장
            Assert.AreEqual(30, rewarded.tempCurrency); // 실제 전투 보상 한 번만 기록
            Assert.AreEqual(1, rewarded.battleRecords.Count); // 이어한 같은 전투의 조우 기록이 하나인지 확인
            Assert.AreEqual(room, rewarded.battleRecords[0].roomId); // 클리어 결과가 어느 방의 기록인지 확인
            Assert.IsTrue(rewarded.battleRecords[0].rewardClaimed); // 지급 기록을 방 결과와 함께 보관

            yield return ResumeFromDisk(); // 전투 결과 저장에서 허브 이어하기로 재진입
            stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 복원한 현재 방과 진행
            Assert.AreEqual(GameplayStateType.Exploration, stage.State); // 클리어한 빈 방에서 바로 이동을 재개
            Assert.AreEqual(RoomType.Empty, stage.Rooms.Current.VisibleType); // 복원 과정에서 재등장 판정을 다시 하지 않음
            Assert.AreEqual(room, stage.Session.currentRoomIndex); // 클리어한 동일 방에 유지
            Assert.AreEqual(30, stage.Session.tempCurrency); // 보상을 중복 지급하지 않고 이어가기
            CollectionAssert.AreEqual(rewarded.visitedPath, stage.Session.visitedPath); // 기존 이동 기록 그대로 유지
            Assert.IsNotNull(GameObject.Find("GameplayExploration")); // 실제 탐색 버튼이 있는 이동 화면 표시
            yield return new ExitPlayMode(); // 실제 자동 저장·이어하기 화면 검증 종료
        } // 중단 도전의 화면 복원 확인 끝

        [UnityTest] // 실제 상점 구매와 방문·이어하기 검증
        public IEnumerator Gameplay_ShopRetainsPurchasesAndRefreshAcrossResume() // 방별 상점 상태와 체크포인트 검사
        { // 상점 씬 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 게임과 동일한 Boot 진입
            yield return new EnterPlayMode(); // 실제 정식 씬과 서비스 시작
            yield return WaitForScene(SceneNames.Title); // 타이틀 대기
            InitializeIsolatedProfile(); // 사용자 프로필과 격리된 저장 위치
            GameServices.Save.Data.firstPlayGuide = true; // 새 저장 파일의 상점 튜토리얼 활성화
            GameServices.Save.Data.hubPartyIds = new List<string> { "CH001", "CH006", "CH009", "CH013" }; // 검증 편성
            GameServices.Save.Data.clearedStageIds.Add("STAGE_PROTO_01"); // 재도전 가능한 기존 스테이지
            Assert.IsTrue(GameServices.Scenes.Load(SceneNames.MainHub)); // 정식 허브 입장
            yield return WaitForScene(SceneNames.MainHub); // 허브 메뉴 준비
            EnterStageFromCatalog(); // 기존 입장 조작으로 새 도전 시작
            yield return WaitForScene(SceneNames.Gameplay); // 공통 퍼즐 씬 준비
            var stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 씬에서 제어하는 실제 세션
            var destination = stage.Rooms.Connections[0]; // 검증할 연결 방 번호
            stage.Rooms.GetRoom(destination).roomType = RoomType.Shop; // 확정 시드와 무관하게 상점 돋움
            stage.Rooms.GetRoom(destination).shopId = "PROTO_SHOP_01"; // 실제 상품 풀 키
            ClickRoom(stage, destination); // 0 RunCurrency에서 실제 상점 입장
            Assert.AreEqual(GameplayStateType.Shop, stage.State); // 잔액 제한 없는 상점 열기
            Assert.IsFalse(Object.FindFirstObjectByType<PuzzleManager>().CanAct); // 상점에서 퍼즐 입력 잠금
            Assert.IsFalse(GameObject.Find("GameplayShopOffer1").GetComponent<Button>().interactable); // 재화가 없는 구매 불가
            Assert.AreEqual(4, stage.CurrentShop.offers.Count); // 화면의 네 진열 슬롯
            yield return null; // 실제 상점 조작 안내 표시 대기
            AssertGuide("상점"); // 골드가 없어도 리아의 상점 안내 표시
            AssertLearned(FirstPlayStep.Shop, false); // 상점 진입만으로 이용 완료를 앞당기지 않는지 확인
            ClickGameplay("GameplayShopLeave"); // 상품을 고르지 않고 나가기
            AssertLearned(FirstPlayStep.Shop); // 구매 없이도 상점 교육 완료
            Assert.AreEqual(0, stage.Session.tempCurrency); // 상점 교육에 따른 골드 지출 없음
            stage.Session.tempCurrency = 350; // 기존 구매 검증용 잔액
            ClickRoom(stage, 0); // 입구로 돌아가기
            ClickRoom(stage, destination); // 같은 상점으로 들어가기
            var slot = 0; // 다음 전투에 적용될 상품의 위치
            while (stage.CurrentShop.offers[slot].price == 80) slot++; // 회복 외의 첫 상품 선택
            var id = stage.CurrentShop.offers[slot].itemId; // 보존 여부를 검사할 상품 키
            var price = stage.CurrentShop.offers[slot].price; // 최초 구매 가격
            ClickGameplay($"GameplayShopOffer{slot + 1}"); // 실제 버튼으로 구매 확정
            Assert.AreEqual(GameplayStateType.Exploration, stage.State); // 구매 뒤 같은 씬의 탐험으로 복귀
            Assert.IsTrue(ReadTestSave().suspendedSession.shopStates[0].offers[slot].purchased); // 적용 효과와 함께 기록한 판매 상태
            Assert.AreEqual(id, ReadTestSave().suspendedSession.tempBuffs[0].buffId); // 파일에 보존한 구매 효과
            ClickRoom(stage, 0); // 입구 복귀
            ClickRoom(stage, destination); // 판매 상태가 있는 상점 재방문
            ClickGameplay("GameplayShopRefresh"); // 미판매 상품만 한 번 갱신
            Assert.AreEqual(id, stage.CurrentShop.offers[slot].itemId); // 구매 완료 상품의 고정 위치
            Assert.IsFalse(GameObject.Find("GameplayShopRefresh").GetComponent<Button>().interactable); // 추가 갱신 차단
            var expected = ReadTestSave().suspendedSession; // 갱신까지 기록한 실제 디스크 상태
            yield return ResumeFromDisk(); // 타이틀과 허브의 실제 이어하기 경로
            stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 다시 열린 상점 씬의 실제 상태
            Assert.AreEqual(GameplayStateType.Shop, stage.State); // 중단한 상점으로 곧바로 진입
            Assert.AreEqual(350 - price - 50, stage.Session.tempCurrency); // 구매와 갱신을 반영한 임시 잔액
            Assert.AreEqual(id, stage.Session.tempBuffs[0].buffId); // 다음 전투의 적용 효과 유지
            Assert.IsTrue(stage.CurrentShop.refreshUsed); // 갱신 사용 이력 복원
            for (var index = 0; index < 4; index++) // 각 자리의 진열 순서와 판매 상태 검사
            { // 진열 검증 시작
                var saved = expected.shopStates[0].offers[index]; // 디스크에서 읽은 같은 자리
                var resumed = stage.CurrentShop.offers[index]; // 이어하기 후 같은 자리
                Assert.AreEqual((saved.itemId, saved.price, saved.purchased), (resumed.itemId, resumed.price, resumed.purchased)); // 상품 목록의 일치 확인
            } // 진열 검증 끝
            yield return new ExitPlayMode(); // 실제 화면 통합 검증 종료
        } // 상점 씬 검사 끝

        [UnityTest] // 실제 사건 선택과 체크포인트 복원 확인
        public IEnumerator Gameplay_EventChoiceAndNextRoomGrantAreAppliedOnce() // 화면 조건과 방 이동 효과의 통합 검사
        { // 사건 통합 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 정식 Boot로 진입
            yield return new EnterPlayMode(); // 실제 Unity 씬 시작
            yield return WaitForScene(SceneNames.Title); // 저장 서비스 준비 대기
            InitializeIsolatedProfile(); // 검증 전용 저장 위치
            GameServices.Save.Data.hubPartyIds = new List<string> { "CH001", "CH006", "CH009", "CH013" }; // 입장 가능한 파티
            GameServices.Save.Data.clearedStageIds.Add("STAGE_PROTO_01"); // 고정된 스테이지 입장 흐름
            Assert.IsTrue(GameServices.Scenes.Load(SceneNames.MainHub)); // 정식 허브 열기
            yield return WaitForScene(SceneNames.MainHub); // 스테이지 목록 준비 대기
            EnterStageFromCatalog(); // 게임의 입장 버튼 사용
            yield return WaitForScene(SceneNames.Gameplay); // 같은 퍼즐 씬 진입 확인
            var stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 현재 씬의 도전
            var roomId = stage.Rooms.Connections[0]; // 입구와 붙은 검증 방
            var room = stage.Rooms.GetRoom(roomId); // 맵에 먼저 배치된 조우 사본
            room.roomType = RoomType.Event; // 배치 시드와 무관한 사건 설정
            room.eventId = "PROTO_EVENT_01"; // 실제 게임 데이터의 사건 키
            ClickRoom(stage, roomId); // 실제 이동 버튼으로 사건 방 입장
            Assert.AreEqual(GameplayStateType.Event, stage.State); // 사건 패널 전환 확인
            Assert.IsFalse(GameObject.Find("GameplayEventChoice1").GetComponent<Button>().interactable); // 잔액과 부상 조건의 제한 확인
            Assert.AreEqual(GameplayStateType.Event, ReadTestSave().suspendedSession.gameplayState); // 미해결 사건에서의 시작 자동 저장
            Assert.Throws<System.IO.IOException>(() => ChooseEventWithFailedSave()); // 효과 도중 기록 실패의 재시도 가능성
            Assert.IsFalse(room.isEmpty); // 저장 실패 후 사건 복원
            Assert.AreEqual(0, stage.Session.nextRoomCurrency); // 적용 전 다음 방 효과로 원복
            Assert.IsEmpty(stage.Session.tempBuffs); // 적용 전 임시 효과 목록으로 원복
            ClickGameplay("GameplayEventChoice3"); // 실제 사건 선택 버튼 사용
            Assert.AreEqual(GameplayStateType.Exploration, stage.State); // 선택 후 같은 씬에서 이동 복귀
            Assert.AreEqual("FOLLOW", room.eventChoiceId); // 선택한 사건 기록
            Assert.IsTrue(room.isEmpty); // 재방문에 같은 사건 재생 방지
            Assert.AreEqual(15, ReadTestSave().suspendedSession.nextRoomCurrency); // 다음 이동을 위한 파일 저장
            yield return ResumeFromDisk(); // 타이틀에서 이어하기로 도전 복원
            stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 파일 복원으로 새로 생성한 도전 관리자
            Assert.AreEqual("NEXT_SHIELD", stage.Session.tempBuffs[0].buffId); // 다음 전투 효과 저장 검사
            ClickRoom(stage, 0); // 입구 이동으로 예약된 재화 확정
            Assert.AreEqual(15, ReadTestSave().suspendedSession.tempCurrency); // 성립한 이동의 추가 재화 저장
            ClickRoom(stage, roomId); // 같은 사건의 재방문
            Assert.AreEqual(GameplayStateType.Exploration, stage.State); // 선택이 끝난 방은 이동 상태 유지
            Assert.AreEqual(15, stage.Session.tempCurrency); // 같은 효과의 추가 지급 방지
            yield return new ExitPlayMode(); // 씬 통합 검증 종료
        } // 사건 통합 검사 끝

        [UnityTest] // 두 방의 실제 버튼·체력·페이지·저장 확인
        public IEnumerator Gameplay_RecoveryAndStoryResumeWithoutRepeating() // 회복량과 대화 위치 통합 검증
        { // 회복·스토리 통합 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 정식 Boot 진입
            yield return new EnterPlayMode(); // 실제 Gameplay 실행
            yield return WaitForScene(SceneNames.Title); // 저장 서비스 준비 대기
            InitializeIsolatedProfile(); // 테스트 전용 저장 영역
            GameServices.Save.Data.hubPartyIds = new List<string> { "CH001", "CH006", "CH009", "CH013" }; // 검증 편성
            GameServices.Save.Data.clearedStageIds.Add("STAGE_PROTO_01"); // 공식 스테이지 재도전 준비
            Assert.IsTrue(GameServices.Scenes.Load(SceneNames.MainHub)); // 정식 허브 열기
            yield return WaitForScene(SceneNames.MainHub); // 선택 UI 초기화 대기
            EnterStageFromCatalog(); // 공개 스테이지 버튼으로 입장
            yield return WaitForScene(SceneNames.Gameplay); // 현재 도전의 Gameplay 초기화
            var stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 실제 화면의 도전 관리자
            var maxHp = stage.Session.mainCurrentHp; // 도전 시작 체력
            stage.Session.mainCurrentHp = maxHp - 1; // 회복의 최대 체력 상한 검증 준비
            var recovery = stage.Rooms.Connections[0]; // 입구와 붙은 첫 회복 방
            var room = stage.Rooms.GetRoom(recovery); // 현재 회복 상태를 기록할 방
            room.roomType = RoomType.Recovery; // 배치 시드와 독립된 확정 방 종류
            room.recoveryPercent = 30; // 원본과 같은 체력 비율
            ClickRoom(stage, recovery); // 실제 UI에서 회복 방 진입
            Assert.AreEqual(GameplayStateType.Recovery, stage.State); // 회복 패널 상태 전환
            Assert.IsFalse(Object.FindFirstObjectByType<PuzzleManager>().CanAct); // 회복 중 퍼즐 입력 잠금
            Assert.AreEqual(1, stage.RecoveryAmount(maxHp)); // 잃은 실제 체력까지만 회복
            ClickGameplay("GameplayRecoveryConfirm"); // 현재 방 회복 확정
            Assert.AreEqual(maxHp, ReadTestSave().suspendedSession.mainCurrentHp); // 회복 체력의 파일 저장
            ClickRoom(stage, 0); // 회복 방에서 입구로 복귀
            ClickRoom(stage, recovery); // 같은 방 재방문
            Assert.AreEqual(GameplayStateType.Exploration, stage.State); // 중복 회복 없이 이동 유지
            ClickRoom(stage, 0); // 다음 이야기 방의 검증을 위한 입구 복귀
            room.roomType = RoomType.Story; // 같은 연결을 실제 이야기 방으로 변경
            room.isEmpty = false; // 미확인 이야기 초기 상태
            room.storyId = "PROTO_STORY_01"; // 등록된 두 페이지 스토리 원본
            ClickRoom(stage, recovery); // 실제 UI로 스토리 진입
            Assert.AreEqual(GameplayStateType.Story, stage.State); // 같은 씬 스토리 패널 확인
            Assert.IsNotNull(GameObject.Find("GameplayStoryIllustration").GetComponent<Image>().sprite); // 원본 삽화 표시
            ClickGameplay("GameplayStoryNext"); // 두 번째 페이지까지 읽고 대기
            Assert.AreEqual(1, ReadTestSave().suspendedSession.map.rooms[recovery].storyPage); // 읽던 위치의 파일 저장
            yield return ResumeFromDisk(); // 실제 타이틀에서 중단 스테이지 이어하기
            stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 이어하기로 복원한 새 도전
            Assert.AreEqual(GameplayStateType.Story, stage.State); // 중단한 스토리 패널 재개
            Assert.AreEqual(1, stage.Rooms.Current.storyPage); // 이미 읽은 앞 페이지 건너뜀
            ClickGameplay("GameplayStoryNext"); // 마지막 대화 확인
            Assert.AreEqual(GameplayStateType.Exploration, stage.State); // 같은 씬의 이동 패널로 돌아감
            CollectionAssert.AreEqual(new[] { "PROTO_CORE_TRACES" }, ReadTestSave().suspendedSession.storyFlags); // 실제 완료 플래그 확정
            ClickRoom(stage, 0); // 초기 위치로 돌아가기
            ClickRoom(stage, recovery); // 읽은 같은 이야기 방 재방문
            Assert.AreEqual(GameplayStateType.Exploration, stage.State); // 이미 완료한 이야기 재생 방지
            yield return new ExitPlayMode(); // 검증 전용 도전 종료
        } // 회복·스토리 통합 검사 끝

        [UnityTest] // 정식 허브부터 첫 보스 방·전투 예고 확인
        public IEnumerator Gameplay_FirstBossShowsPhaseAndLocksTheBoard() // 보스 상태와 실제 보석 잠금 및 정산 확인
        { // 첫 보스 화면 통합 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 정식 Boot에서 실행
            yield return new EnterPlayMode(); // 실제 게임 화면 시작
            yield return WaitForScene(SceneNames.Title); // Boot 서비스 초기화 대기
            InitializeIsolatedProfile(); // 검증용 파일에만 이어하기 저장
            GameServices.Save.Data.firstPlayGuide = true; // 첫 플레이의 보상과 성장 안내 활성화
            GameServices.Save.Data.firstPlaySteps = FirstPlayStep.Enter | FirstPlayStep.Connect; // 보석 안내가 끝난 단계에서 보스 검증
            GameServices.Save.Data.hubPartyIds = new List<string> { "CH001", "CH006", "CH009", "CH013" }; // 실제 네 캐릭터의 편성
            Assert.IsTrue(GameServices.Scenes.Load(SceneNames.MainHub)); // 정식 허브로 이동
            yield return WaitForScene(SceneNames.MainHub); // 실제 스테이지 목록 준비
            ClickGameplay("HubStageSelect"); // 합법적인 스테이지 선택 진입
            ClickGameplay("PlanetCampaign"); // 기존 챕터 캠페인의 스테이지 목록 열기
            var buttons = GameObject.Find("StageChoiceList").GetComponentsInChildren<Button>(); // 현재 챕터의 실제 도전 후보
            var bossButton = System.Array.Find(buttons, button => button.GetComponentInChildren<TMP_Text>().text.StartsWith("스테이지 5 ")); // 다섯 번째 스테이지 표시
            Assert.IsNotNull(bossButton); // 보스 스테이지가 정식 선택 화면에 존재
            ClickGameplay(bossButton.gameObject.name); // 챕터 첫 보스 스테이지 선택
            ClickGameplay("StageReview"); // 실제 편성 확인
            ClickGameplay("StageEnter"); // 확인한 스테이지에 입장
            yield return WaitForScene(SceneNames.Gameplay); // 공통 Gameplay 씬 진입
            var hud = Object.FindFirstObjectByType<GameplayUIController>(); // 현재 실제 게임 화면
            var stage = hud.Stage; // 도전에서 생성한 보스 방과 경로
            Assert.AreEqual("STAGE_CH01_05", stage.Session.stageId); // 허브에서 선택한 스테이지 원본 확인
            Assert.IsFalse(StageEntry.IsUnlocked(GameServices.Data.Database.GetStage("STAGE_CH02_01"), ReadTestSave())); // 핵심 회복 전 다음 지역 잠금
            Assert.AreEqual(GameplayStateType.Story, stage.State); // 보스 스테이지 입구의 지역 문맥 표시
            ClickGameplay("GameplayStoryNext"); // 첫 지역 소개에서 다음 문장
            ClickGameplay("GameplayStoryNext"); // 지역 소개를 마치고 실제 이동
            MoveThroughHudToBattle(stage, stage.Session.map.goalRoomId); // 생성된 지도에서 보스 방을 실제로 찾아가기
            Assert.AreEqual(GameplayStateType.Boss, stage.State); // 동일 씬의 보스 전투 상태
            var bossNeighbor = stage.Rooms.GetRoom(stage.Rooms.Current.connectedRoomIds[0]); // 보스 방 앞에 있는 사건 방
            Assert.AreEqual("SALVAGE", bossNeighbor.eventChoiceId); // 보스에 오기 전에 실제 사건 선택 저장
            var card = Object.FindFirstObjectByType<EnemyHudView>(); // 현재 표시하는 보스 카드
            Assert.AreEqual("HP 3000 / 3000", card.transform.Find("HpLabel").GetComponent<TMP_Text>().text); // 실제 체력 표시
            Assert.AreEqual("제1지역의 수호자", card.transform.Find("NameLabel").GetComponent<TMP_Text>().text); // 화면에는 적 이름만 표시
            var portrait = (RectTransform)card.transform.Find("Portrait"); // 실제 보스 스프라이트 크기
            Assert.AreEqual(145f * 0.52f * 4f, portrait.sizeDelta.y, 0.1f); // 단일 보스의 가로·세로 네 배 확대
            Assert.IsNull(card.transform.Find("ActionLabel")); // 기술명과 상세 예고 UI 제거
            Assert.IsNull(card.transform.Find("DetailLabel")); // 피해 수치와 대상의 상세 UI 제거
            var field = typeof(GameplayUIController).GetField("battleManager", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); // 실제 보스 전투에 접근할 검증용 필드
            var runtime = (BattleManager)field.GetValue(hud); // 현재 씬의 전투 관리자
            runtime.Encounter.ApplyEnemyStatus(0, BattleStatusKind.DamageOverTime, 1501m, 1); // 지속 피해로 페이즈 관찰 조건 재현
            ClickGameplay("GameplayBattlePass"); // 첫 턴 넘기기와 다음 턴 실제 지속 피해 발동
            Assert.AreEqual(2, runtime.Encounter.EnemyAction(0).Phase); // UI 간소화 뒤에도 같은 체력 경계에서 페이즈 전환
            Assert.AreEqual("행동까지 1턴", card.transform.Find("CountLabel").GetComponent<TMP_Text>().text); // 적 상태 정보에는 남은 행동 턴을 표시
            ClickGameplay("GameplayBattlePass"); // 두 번째 턴 넘기기로 강화 패턴 발동
            var board = Object.FindFirstObjectByType<PuzzleManager>().Board; // 실제로 영향받은 퍼즐 보드
            var locked = 0; // 보스가 잠근 보석 칸 수
            for (var index = 0; index < board.CellCount; index++) if (board.IsLocked(board.FromIndex(index))) locked++; // 보드의 실제 잠금 확인
            Assert.AreEqual(4, locked); // 예고한 보드 방해 강도 일치
            runtime.Encounter.ApplyEnemyStatus(0, BattleStatusKind.DamageOverTime, 3000m, 1); // 보스 처치 이후 화면의 결정적 검증
            ClickGameplay("GameplayBattlePass"); // 다음 턴 시작의 실제 전투 승리 판정
            Assert.AreEqual(GameplayStateType.Reward, stage.State); // 실제 보스 처치의 보상 확인
            Assert.AreEqual(0, stage.CurrentBattle.grantedRunCurrency); // 보스는 스테이지 클리어에서만 지급
            yield return null; // 첫 승리의 실제 보상 안내 갱신
            AssertGuide("첫 승리 보상"); // 첫 보상 화면을 알려 주는 리아 말풍선
            ClickGameplay("GameplayRewardContinue"); // 승리 확인 후 핵심 회복 스토리 시작
            AssertLearned(FirstPlayStep.Victory); // 결과를 확인하고 이어간 뒤의 완료 기록
            Assert.AreEqual(GameplayStateType.Story, stage.State); // 보상을 먼저 지급하지 않는 핵심 회복
            ClickGameplay("GameplayStoryNext"); // 핵심 회복의 마지막 페이지에서 일시 중단
            yield return ResumeFromDisk(); // 파일에 저장된 보스 이후 페이지에서 이어하기
            stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 디스크에서 복구한 챕터 도전
            Assert.AreEqual(GameplayStateType.Story, stage.State); // 체크포인트가 보스 승리 후 장면을 다시 열기
            Assert.AreEqual(1, stage.Rooms.Current.storyPage); // 마지막 핵심 회복 장면의 페이지 보존
            ClickGameplay("GameplayStoryNext"); // 핵심 회복 완료 플래그 확정
            Assert.AreEqual(GameplayStateType.Reward, stage.State); // 끝낸 핵심 회복 뒤 영구 정산 준비
            ClickGameplay("GameplayRewardContinue"); // 보상과 다음 챕터를 함께 저장
            Assert.AreEqual(GameplayStateType.Cleared, stage.State); // 보스 스테이지 정산 완료
            var saved = ReadTestSave(); // 원자적으로 확정한 진행 파일
            Assert.IsTrue(saved.clearedStageIds.Contains("STAGE_CH01_05")); // 클리어 저장 검증
            Assert.AreEqual(2, saved.currentChapter); // 다음 챕터 진입 해금
            Assert.IsTrue(StageEntry.IsUnlocked(GameServices.Data.Database.GetStage("STAGE_CH02_01"), saved)); // 실제 다음 챕터 입장 가능 처리
            CollectionAssert.Contains(saved.unlockedCharacterIds, "CH017"); // 새 캐릭터 보유 목록 등록
            Assert.AreEqual("SKILL_CH017_01", saved.characters.Find(progress => progress.characterId == "CH017").selectedSkillId); // 신규 캐릭터 편성과 스킬 강화의 기본 기록
            Assert.IsFalse(saved.hasSuspendedSession); // 보스 클리어 확정 후 이어하기 기록 정리
            AssertLearned(FirstPlayStep.Settlement); // 실제 보상과 함께 기록한 튜토리얼 정산
            yield return null; // 실제 클리어 화면의 리아 안내 배치
            AssertGuide("스테이지 정산"); // 보상 결과에서 허브로 돌아가는 첫 안내
            ClickGameplay("GameplayClearedReturn"); // 실제 클리어 화면 버튼으로 허브 복귀
            yield return WaitForScene(SceneNames.MainHub); // 정식 허브 화면의 진행 갱신 대기
            AssertGuide("캐릭터 성장"); // 정산 이후 실제 성장 메뉴 안내
            AssertLearned(FirstPlayStep.Growth, false); // 성장 탭을 열기 전 완료되지 않은 단계
            ClickGameplay("HubNavGrowth"); // 실제 성장 메뉴 입장
            AssertLearned(FirstPlayStep.Growth); // 강화 구매 없이 학습 완료
            ClickGameplay("HubNavHome"); // 기존 검증의 허브 홈 경로 복원
            ClickGameplay("HubStageSelect"); // 허브에서 행성 탐색 열기
            ClickGameplay("PlanetCampaign"); // 기존 캠페인의 진행 정보 보기
            ClickGameplay("StagePrevChapter"); // 보스를 처치한 이전 챕터 보기
            Assert.That(GameObject.Find("StageChoice05").GetComponentInChildren<TMP_Text>().text, Does.Contain("클리어")); // 캠페인 목록에서 보스 스테이지의 완료 상태 확인
            ClickGameplay("HubNavHome"); // 보유 캐릭터를 표시하는 허브 홈으로 복귀
            Assert.That(GameObject.Find("HubRosterProgress").GetComponent<TMP_Text>().text, Does.Contain("17")); // 첫 해금 후보가 보유 목록에 추가
            yield return new ExitPlayMode(); // 보스 정식 씬 검증 종료
        } // 첫 보스 화면 통합 검사 끝

        [UnityTest] // 플레이어 입력과 실제 완료 화면 검증
        public IEnumerator Gameplay_TutorialRecordsAllNineSuccessfulActions() // 조작 학습과 새 도전 이후 완료 상태 확인
        { // 실제 조작 안내 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 정식 게임 진입
            yield return new EnterPlayMode(); // 실제 Unity 게임 화면 실행
            yield return WaitForScene(SceneNames.Title); // 프로필 초기화 대기
            InitializeIsolatedProfile(); // 검증 프로필과 플레이어 데이터 분리
            GameServices.Save.Data.hubPartyIds = new List<string> { "CH001", "CH006", "CH009", "CH013" }; // 조작 연습의 대표 편성
            GameServices.Save.Data.clearedStageIds.Add("STAGE_PROTO_01"); // 첫 스테이지 재도전 가능 상태
            Assert.IsTrue(GameServices.Scenes.Load(SceneNames.MainHub)); // 허브에서 실제 스테이지 선택
            yield return WaitForScene(SceneNames.MainHub); // 정식 허브 버튼 준비
            EnterStageFromCatalog(); // 첫 스테이지의 정상 입장
            yield return WaitForScene(SceneNames.Gameplay); // 안내와 보드 초기화 대기
            var hint = GameObject.Find("GameplayTutorialLesson").GetComponent<TMP_Text>(); // 첫 진입에 열린 조작 카드
            Assert.That(hint.text, Does.Contain("0/9")); // 이전 조작 기록이 없는 안내
            var stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 도전과 방의 실제 상태
            var room = stage.Rooms.GetRoom(stage.Rooms.Connections[0]); // 일정한 순서로 검증할 첫 방
            room.roomType = RoomType.Battle; // 상점이나 회복이 아닌 첫 전투 준비
            room.enemyIds = new List<string> { "EN001", "EN001" }; // 실제 대상 변경과 조작을 위한 적 두 마리
            ClickRoom(stage, room.roomId); // 실제 이동 첫 조작 완료
            var enemyCards = GameObject.Find("GameplayEnemyStrip").GetComponentsInChildren<EnemyHudView>(); // 보드 상단의 실제 공격 대상 카드
            ClickGameplay(enemyCards[1].gameObject.name); // 두 번째 생존 적을 대상으로 선택
            ClickGameplay("GameplaySkill1"); // 실제 메인 스킬 버튼 사용
            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 진행 이벤트를 내는 실제 퍼즐
            var feedback = GameObject.Find("GameplayPuzzleFeedback").GetComponent<TMP_Text>(); // 현재 퍼즐 결과 문구
            var first = new BoardPosition(0, 0); // 되돌리기 시작 위치
            var second = new BoardPosition(0, 1); // 되돌릴 두 번째 보석
            Assert.IsTrue(puzzle.BeginConnection(first)); // 실제 드래그 경로 시작
            Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(second)); // 옆 보석을 경로에 추가
            Assert.AreEqual(ConnectionResult.Backtracked, puzzle.ExtendConnection(first)); // 이전 보석으로 되돌리기
            Assert.That(feedback.text, Does.Contain("되돌리기")); // 명확한 되돌리기 표시
            puzzle.EndConnection(true); // 보드 밖 놓기로 턴 유지와 경로 취소
            Assert.AreEqual("연결 취소", feedback.text); // 실제 보드 밖 취소 피드백
            ClickGameplay("GameplayBattlePass"); // 보석 없이 첫 턴 소비
            for (var turn = 0; turn < 3; turn++) // 5연속 세 번으로 피버 충전
            { // 실제 5연속 경로 설정 시작
                for (var column = 0; column < 5; column++) // 같은 종류의 보석 다섯 칸 준비
                { // 검증 보석 설정 시작
                    var position = new BoardPosition(0, column); // 낙하 결과가 보일 맨 아래 칸
                    puzzle.Board[position] = GemType.Heal; // 적을 처치하지 않으면서 콤보 확인
                    puzzle.Board.SetSpecial(position, false); // 각 연결의 시작은 일반 보석
                    if (column == 0) Assert.IsTrue(puzzle.BeginConnection(position)); // 첫 보석에서 드래그 시작
                    else Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(position)); // 같은 종류 네 칸까지 이어 추가
                } // 검증 보석 설정 끝
                puzzle.EndConnection(false); // 보드 안에서 실제 경로 확정
                Assert.That(feedback.text, Does.Contain("제거 중")); // 확정 즉시 제거 안내 표시
                var deadline = Time.realtimeSinceStartup + 5f; // 낙하 완료 제한 시각
                while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) yield return null; // 실제 제거·낙하·보충 대기
                Assert.IsFalse(puzzle.IsResolving); // 실제 보드가 정리된 상태
                if (turn == 0) Assert.That(feedback.text, Does.Contain("강화 보석 생성")); // 첫 콤보에서 생성 피드백 확인
            } // 실제 5연속 경로 설정 끝
            Assert.That(feedback.text, Does.Contain("피버 발동")); // 게이지 충전 후 실제 다음 턴 안내
            Assert.AreEqual(TutorialAction.All, ReadTestSave().tutorialActions); // 성공한 아홉 조작을 영구 파일에 확정
            Assert.That(hint.text, Does.Contain("조작 연습 완료")); // 완료 상태와 재사용 안내 표시
            yield return ResumeFromDisk(); // 정식 타이틀과 허브로 파일을 다시 읽기
            Assert.IsNull(GameObject.Find("GameplayTutorialPanel")); // 완료 후 기본적으로 안내 접기
            ClickGameplay("GameplayTutorialOpen"); // 필요할 때 같은 조작 안내 다시 열기
            Assert.That(GameObject.Find("GameplayTutorialLesson").GetComponent<TMP_Text>().text, Does.Contain("조작 연습 완료")); // 파일에서 유지한 튜토리얼 완료
            yield return new ExitPlayMode(); // 튜토리얼 통합 검증 종료
        } // 실제 조작 안내 검사 끝

        [UnityTest] // 효과음·옵션·정식 Canvas의 Unity 통합 검증
        public IEnumerator GameOptions_SavesChangesAndKeepsTheCentralCanvas() // 실제 설정 버튼과 에셋 검사
        { // 정식 옵션 검사 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset"); // 전체 효과음과 한국어 텍스트 원본
            foreach (GameSound cue in System.Enum.GetValues(typeof(GameSound))) // 일곱 효과음의 실제 에셋 확인
            { // 데이터베이스 참조 검사 시작
                var clip = database.AudioCues.Get(cue); // 행동과 연결할 오디오
                Assert.IsNotNull(clip, cue.ToString()); // 배포 가능한 WAV 에셋 연결
                Assert.That(clip.length, Is.GreaterThan(0.05f)); // 음성이 비어 있지 않은 재생 길이
            } // 데이터베이스 참조 검사 끝
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 정식 앱 시작
            yield return new EnterPlayMode(); // 실제 타이틀 조작 검증
            yield return WaitForScene(SceneNames.Title); // 설정 조작 준비 대기
            InitializeIsolatedProfile(); // 플레이어 설정을 변경하지 않는 검증용 경로
            var canvas = Object.FindFirstObjectByType<CanvasScaler>(); // 타이틀의 실제 해상도 설정
            Assert.AreEqual(new Vector2(1920f, 1080f), canvas.referenceResolution); // 문서의 기준 화면 크기
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, canvas.screenMatchMode); // 화면비 차이의 여백 확장
            ClickGameplay("SettingsButton"); // 실제 타이틀 설정 창 표시
            Assert.That(GameObject.Find("SettingsLanguage").GetComponent<TMP_Text>().text, Does.Contain("한국어")); // 한국어 Text Key 적용
            ClickGameplay("SettingsReduceMotion"); // 보드 연출 단축 선택
            ClickGameplay("SettingsAutoTutorial"); // 조작 안내 자동 표시 해제
            ClickGameplay("SettingsRightClick"); // 우클릭 취소 해제
            ClickGameplay("SettingsDisplayMode"); // 기존 전체 화면에서 창 모드 선택
            var slider = GameObject.Find("MasterRow").GetComponentInChildren<Slider>(); // 실제 마스터 볼륨 조작
            slider.value = 31f; // 드래그와 같은 즉시 반영
            Assert.AreEqual(31, GameServices.Audio.GetVolume(VolumeChannel.Master)); // 적용된 볼륨 확인
            ClickGameplay("CloseButton"); // 지연된 볼륨까지 옵션 파일 확정
            var folder = SessionState.GetString(SaveDirectoryKey, ""); // 테스트 전용 저장 폴더
            var saved = JsonUtility.FromJson<SettingsData>(File.ReadAllText(Path.Combine(folder, "settings.json"))); // 실제 저장된 설정 파일 읽기
            Assert.AreEqual((false, true, false, false, 31), (saved.fullScreen, saved.reduceMotion, saved.autoTutorial, saved.rightClickCancels, saved.masterVolume)); // 실제 선택을 모두 파일에 반영
            GameServices.Save.Initialize(GameServices.Data.Database, folder); // 게임을 다시 켠 것과 같은 옵션 재로딩
            Assert.IsTrue(GameServices.Save.Settings.reduceMotion); // 연출 설정 유지
            Assert.IsFalse(GameServices.Save.Settings.rightClickCancels); // 마우스 조작 설정 유지
            yield return new ExitPlayMode(); // 옵션 통합 검증 종료
        } // 정식 옵션 검사 끝

        [UnityTest] // 실제 조우 두 번과 자동 저장 흐름으로 반액 지급 검증
        public IEnumerator Gameplay_RespawnPaysHalfExactlyOnceAndKeepsItAcrossResume() // 재등장과 보상 중복 방지 통합 검증
        { // 동일 방 재등장 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 실제 Boot와 저장 서비스 사용
            yield return new EnterPlayMode(); // 정식 게임 흐름 실행
            yield return WaitForScene(SceneNames.Title); // 타이틀 화면 준비 대기
            InitializeIsolatedProfile(); // 실제 사용자 데이터와 분리한 저장 경로
            GameServices.Save.Data.hubPartyIds = new List<string> { "CH001", "CH006", "CH009", "CH013" }; // 기존 대표 편성
            GameServices.Save.Data.clearedStageIds.Add("STAGE_PROTO_01"); // 첫 스테이지의 재도전 진입
            Assert.IsTrue(GameServices.Scenes.Load(SceneNames.MainHub)); // 스테이지 선택을 위한 허브 진입
            yield return WaitForScene(SceneNames.MainHub); // 실제 입장 조작 대기
            EnterStageFromCatalog(); // 공개 버튼으로 첫 스테이지 진입
            yield return WaitForScene(SceneNames.Gameplay); // 세션과 보드 준비 대기
            var stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 정식 화면의 현재 도전
            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 보석으로 직접 공격하는 보드
            var model = stage.Session.map; // 현재 스테이지의 생성 맵
            var room = stage.Rooms.GetRoom(stage.Rooms.Connections[0]); // 반복 진입할 첫 연결 방
            room.roomType = RoomType.Battle; // 스테이지 클리어와 독립된 일반 전투
            room.enemyIds = new List<string> { "EN001" }; // 기본 30 보상을 주는 일반 적
            room.rewardId = "PROTO_REWARD_BATTLE"; // 정식 게임의 일반 승리 보상표
            if (model.goalRoomId == room.roomId) model.goalRoomId = model.rooms.Count - 1 == room.roomId ? 1 : model.rooms.Count - 1; // 시드와 관계없이 목표 클리어에서 제외
            model.respawnChance = 1f; // 검증에서 재등장 시점을 통제하는 확률
            ClickRoom(stage, room.roomId); // 실제 첫 전투 진입
            FinishWithRealGemPath(puzzle); // 미리 정한 보석 경로로 첫 조우 승리
            var deadline = Time.realtimeSinceStartup + 10f; // 첫 조우의 보충 완료 제한
            while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) yield return null; // 보충 뒤 실제 보상 화면 대기
            Assert.AreEqual(GameplayStateType.Reward, stage.State); // 첫 조우의 승리 확정
            Assert.AreEqual(30, ReadTestSave().suspendedSession.tempCurrency); // 정식 보상의 처음 지급
            ClickGameplay("GameplayRewardContinue"); // 최초 보상 이후 다시 지도 탐색
            ClickRoom(stage, 0); // 입구로 이동해 방을 비움
            ClickRoom(stage, room.roomId); // 최초 클리어한 방에서 재등장 전투 발생
            Assert.IsTrue(stage.CurrentBattle.respawned); // 조우를 새 재등장 전투로 분류
            Assert.AreEqual(2, stage.CurrentBattle.number); // 동일 방의 두 번째 독립 조우
            FinishWithRealGemPath(puzzle); // 같은 종류의 실제 공격과 보충 처리
            deadline = Time.realtimeSinceStartup + 10f; // 재등장 전투 처리 완료 제한
            while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) yield return null; // 모든 보석 효과와 보충 대기
            Assert.AreEqual(15, stage.CurrentBattle.grantedRunCurrency); // 재등장 조우의 수치형 보상 절반
            Assert.AreEqual(45, ReadTestSave().suspendedSession.tempCurrency); // 최초 30과 재등장 15 누적
            Assert.IsFalse(stage.TryFinishBattle(BattleOutcome.Victory, 100)); // 같은 승리 알림의 중복 반영 차단
            yield return ResumeFromDisk(); // 실제 이어하기로 재등장 보상 저장 검증
            stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 파일에서 복구한 도전 상태
            Assert.AreEqual(GameplayStateType.Exploration, stage.State); // 정산된 방에서 이동 가능 상태 재개
            Assert.AreEqual(RoomType.Empty, stage.Rooms.Current.VisibleType); // 재등장에 승리한 방의 빈 상태 복원
            Assert.AreEqual(45, stage.Session.tempCurrency); // 재개 과정에서 추가 지급 없음
            Assert.AreEqual(2, stage.Session.battleRecords.Count); // 복원 중 별개 전투 기록이 접수되지 않음
            yield return new ExitPlayMode(); // Unity 통합 검사 종료
        } // 동일 방 재등장 검사 끝

        private static void ChooseEventWithFailedSave() // 실제 도전 상태에서 파일 오류 재현
        { // 저장 오류 시뮬레이션 시작
            var stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 씬의 현재 사건
            stage.TryChooseEvent(2, 100, _ => throw new System.IO.IOException("test")); // 임시 효과를 주는 선택의 파일 오류
        } // 저장 오류 시뮬레이션 끝

        private static void ClickRoom(StageManager stage, int room) // 실제 위치의 방향으로 방 이동
        { // 목적지 화살표 검색 시작
            CollectionAssert.Contains(stage.Rooms.Connections, room); // 현재 방과 연결된 다음 방인지 확인
            var from = stage.Rooms.Current; // 현재 미니맵 방의 좌표
            var to = stage.Rooms.GetRoom(room); // 선택한 연결 방 좌표
            var slot = (to.x - from.x, to.y - from.y) switch // 격자 좌표에 해당하는 고정 버튼 번호
            { // 목적지 방향 확인 시작
                (-1, 0) => 1, // 왼쪽 화살표
                (0, 1) => 2, // 위쪽 화살표
                (1, 0) => 3, // 오른쪽 화살표
                (0, -1) => 4, // 아래쪽 화살표
                _ => throw new System.InvalidOperationException("연결된 방이 상하좌우에 없습니다.") // 유효하지 않은 경로 좌표를 테스트에서 검출
            }; // 목적지 방향 확인 끝
            ClickGameplay($"GameplayMove{slot}"); // 정식 탐험 화면의 화살표 입력
        } // 목적지 화살표 검색 끝

        private static void ClickGameplay(string key) // 실제 공개 씬의 버튼 입력
        { // 버튼 조작 시작
            var button = GameObject.Find(key)?.GetComponent<Button>(); // 활성 화면에 연결된 실제 버튼
            Assert.IsNotNull(button, key); // 조작의 연결 상태 검사
            Assert.IsTrue(button.interactable, key); // 승인된 UI 조작만 실행
            button.onClick.Invoke(); // 실제 클릭과 같은 리스너 실행
        } // 버튼 조작 끝

        private static void VerifyMainHubPanels() // 메인 허브의 실제 내비게이션과 진행 표시
        { // 허브의 홈 상태 확인 시작
            var home = GameObject.Find("HubHomePanel"); // 초기 홈 패널
            Assert.IsNotNull(home, "정식 MainHub 홈 패널"); // 타이틀 진입과 같은 기본 상태
            Assert.IsNull(GameObject.Find("SettingsPanel"), "허브 첫 화면에 설정 창이 열리면 안 됩니다."); // 기본 상태에서 탐색 버튼 입력 차단 방지
            Assert.IsNull(GameObject.Find("HubHeader")); // 허브 상단 정보 바 제거 확인
            var options = GameObject.Find("HubSettingsButton").GetComponent<RectTransform>(); // 독립 설정 버튼의 실제 화면 범위
            Assert.AreEqual(options.rect.width, options.rect.height); // 설정 버튼의 정사각형 크기 확인
            var gear = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Generated/hud_gear.png"); // 전투 설정과 함께 사용하는 톱니바퀴 원본
            Assert.IsNotNull(gear); // 톱니바퀴 원본의 임포트 확인
            Assert.AreSame(gear, GameObject.Find("HubSettingsGear").GetComponent<Image>().sprite); // 전투 설정과 같은 톱니바퀴 연결
            ClickGameplay("HubSettingsButton"); // 톱니바퀴 버튼에서 기존 설정 열기
            Assert.IsNotNull(GameObject.Find("SettingsPanel")); // 볼륨과 옵션의 공통 설정 창 확인
            ClickGameplay("CloseButton"); // 설정 창을 닫고 허브 조작 복귀
            Assert.That(GameObject.Find("HubRosterProgress").GetComponent<TMP_Text>().text, Does.Contain("16")); // 실제 시작 보유 캐릭터 수 표시
            Assert.IsFalse(GameObject.Find("HubContinue").GetComponent<Button>().interactable); // 중단 세션이 없을 때 이어하기 잠금
            var sceneHandle = SceneManager.GetActiveScene().handle; // 패널 전환 전 허브 씬 인스턴스
            GameObject.Find("HubNavCharacters").GetComponent<Button>().onClick.Invoke(); // 실제 캐릭터 메뉴 클릭
            Assert.IsTrue(GameObject.Find("HubCharactersPanel") != null); // 같은 허브의 캐릭터 내비게이션 표시
            VerifyCharacterProfile(); // 실제 목록과 선택한 캐릭터의 상세 정보 검증
            Assert.IsFalse(home.activeSelf); // 홈 패널과 겹치지 않게 비활성
            GameObject.Find("HubNavGrowth").GetComponent<Button>().onClick.Invoke(); // 성장 메뉴 클릭
            Assert.IsTrue(GameObject.Find("HubGrowthPanel") != null); // 성장 패널 표시
            Assert.That(GameObject.Find("HubGrowthOverview").GetComponent<TMP_Text>().text, Does.Contain("125")); // 성장 화면에서 확인하는 저장 재화
            Assert.IsNotNull(GameObject.Find("GrowthCharacterRoster"), "성장 패널의 보유 캐릭터 목록"); // 실제 성장 조작의 시작 화면 확인
            VerifyGrowth(); // 대표 스킬 강화와 공용 재화 저장 확인
            GameObject.Find("HubNavFormation").GetComponent<Button>().onClick.Invoke(); // 편성 메뉴 클릭
            Assert.IsTrue(GameObject.Find("HubFormationPanel") != null); // 편성 패널 표시
            VerifyPartyEditor(); // 실제 메인과 패시브 후보 조작 검증
            GameObject.Find("HubNavStages").GetComponent<Button>().onClick.Invoke(); // 스테이지 선택 메뉴 클릭
            Assert.IsTrue(GameObject.Find("HubStagesPanel") != null); // 스테이지 선택 패널 표시
            GameObject.Find("HubNavHome").GetComponent<Button>().onClick.Invoke(); // 허브의 홈 버튼 클릭
            Assert.AreSame(home, GameObject.Find("HubHomePanel")); // 이미 열었던 같은 홈 화면 유지
            Assert.AreEqual(sceneHandle, SceneManager.GetActiveScene().handle); // 패널 전환 중 같은 씬 유지
        } // 허브의 홈 상태 확인 끝

        private static void VerifyCharacterProfile() // 정식 캐릭터 목록과 상세 패널 검사
        { // 캐릭터 정보 검사 시작
            var roster = GameObject.Find("CharacterRoster"); // 실제 캐릭터 화면의 목록
            Assert.IsNotNull(roster, "정식 보유 캐릭터 목록"); // 캐릭터 패널 내부에 실제 자리 존재
            Assert.AreEqual(16, roster.GetComponentsInChildren<Button>().Length); // 시작 보유 캐릭터 16명의 실제 조작 버튼
            GameObject.Find("CharacterSlot05").GetComponent<Button>().onClick.Invoke(); // 마법형 캐릭터 선택
            Assert.That(GameObject.Find("CharacterName").GetComponent<TMP_Text>().text, Does.Contain("CH005")); // 선택한 캐릭터 식별자 표시
            Assert.AreSame(GameServices.Data.Database.GetGem(GemType.Magic).Icon, GameObject.Find("CharacterPreview").GetComponent<Image>().sprite); // 유형에 맞는 실제 프리뷰 이미지
            Assert.That(GameObject.Find("CharacterGrowth").GetComponent<TMP_Text>().text, Does.Contain("42 / 175")); // 현재 성장 경험치와 필요량
            Assert.That(GameObject.Find("CharacterStats").GetComponent<TMP_Text>().text, Does.Contain("122")); // 레벨을 적용한 마법 공격력
            Assert.That(GameObject.Find("CharacterSkill").GetComponent<TMP_Text>().text, Does.Contain("SKILL_CH005_01")); // 실제 보유 대표 스킬
            Assert.That(GameObject.Find("CharacterPassive").GetComponent<TMP_Text>().text, Does.Contain(GameServices.Data.Database.GetCharacter("CH005").Passive.Id)); // 고유 패시브의 실제 식별자
            Assert.IsFalse(GameObject.Find("CharacterSetSkill").GetComponent<Button>().interactable); // 이미 지정된 대표 스킬의 중복 저장 방지
        } // 캐릭터 정보 검사 끝

        private static void VerifyGrowth() // 실제 성장 패널의 강화 입력과 저장 확인
        { // 성장 버튼 확인 시작
            var roster = GameObject.Find("GrowthCharacterRoster"); // 현재 게임 성장 후보 목록
            Assert.AreEqual(16, roster.GetComponentsInChildren<Button>().Length); // 실제 보유 캐릭터 16명이 성장 후보
            GameObject.Find("GrowthCharacter05").GetComponent<Button>().onClick.Invoke(); // 확인할 마법형 캐릭터 선택
            Assert.That(GameObject.Find("GrowthIdentity").GetComponent<TMP_Text>().text, Does.Contain("42 / 175")); // 실제 캐릭터 레벨과 경험치
            Assert.That(GameObject.Find("GrowthCost").GetComponent<TMP_Text>().text, Does.Contain("100")); // 1단계에서 2단계로 강화 비용
            var enhance = GameObject.Find("GrowthEnhance").GetComponent<Button>(); // 실제 대표 스킬 강화 버튼
            Assert.IsTrue(enhance.interactable); // 초기 성장 재화가 첫 비용을 충족
            enhance.onClick.Invoke(); // 실제 성장 강화와 디스크 저장
            var saved = ReadTestSave(); // 디스크에서 읽은 강화 후 저장
            Assert.AreEqual(25, saved.permanentCurrency); // 공용 성장 재화에서 100 차감
            Assert.AreEqual(2, CharacterProfileService.SkillLevel(CharacterProfileService.FindProgress(saved, "CH005"), "SKILL_CH005_01")); // 실제 대표 스킬 강화 레벨
            Assert.That(GameObject.Find("HubGrowthOverview").GetComponent<TMP_Text>().text, Does.Contain("25")); // 성장 화면의 공용 잔액 갱신
            Assert.IsFalse(enhance.interactable); // 다음 강화 비용에 못 미치는 잔액 거부
        } // 성장 버튼 확인 끝

        private static void VerifyPartyEditor() // 실제 슬롯과 보유 캐릭터 조작 확인
        { // 편성 조작 검사 시작
            var roster = GameObject.Find("PartyRoster"); // 편성 가능한 보유 캐릭터 목록
            Assert.IsNotNull(roster, "정식 파티 편성 후보 목록"); // 실제 선택 가능한 목록 존재
            Assert.AreEqual(16, roster.GetComponentsInChildren<Button>().Length); // 시작 보유 캐릭터 모두 후보에 표시
            var slot = GameObject.Find("PartySlot02").GetComponent<Button>(); // 패시브 첫째 자리
            var name = GameObject.Find("PartySlot02Name").GetComponent<TMP_Text>(); // 선택한 슬롯의 캐릭터와 대표 스킬
            var confirm = GameObject.Find("PartyConfirm").GetComponent<Button>(); // 저장된 편성을 바꾸는 확정 버튼
            slot.onClick.Invoke(); // 패시브 첫째 자리를 선택
            GameObject.Find("PartyClearSlot").GetComponent<Button>().onClick.Invoke(); // 자리 비우기
            Assert.IsFalse(confirm.interactable); // 빈자리가 있는 편성의 저장 차단
            GameObject.Find("PartyCandidate01").GetComponent<Button>().onClick.Invoke(); // 메인과 중복인 캐릭터 선택 시도
            Assert.IsFalse(confirm.interactable); // 중복 캐릭터로 편성 확정 불가
            GameObject.Find("PartyCandidate06").GetComponent<Button>().onClick.Invoke(); // 보유한 CH006을 패시브 첫째 자리로 선택
            Assert.That(name.text, Does.Contain("CH006")); // 실제 슬롯에서 새 캐릭터 표시
            Assert.That(name.text, Does.Contain("SKILL_CH006_01")); // 슬롯의 대표 스킬 표시
            Assert.IsTrue(confirm.interactable); // 유효한 네 자리 확정 가능
            confirm.onClick.Invoke(); // 실제 버튼으로 격리한 프로필에 확정 편성 저장
            CollectionAssert.AreEqual(new[] { "CH001", "CH006", "CH009", "CH013" }, ReadTestSave().hubPartyIds); // 디스크에 기록한 네 자리 확인
            Assert.IsFalse(confirm.interactable); // 확정 후 동일 편성 중복 저장 잠금
            Assert.That(GameObject.Find("PartyPassive").GetComponent<TMP_Text>().text, Does.Contain(GameServices.Data.Database.GetCharacter("CH006").Passive.Id)); // 패시브 자리의 실제 발동 효과 표시
        } // 편성 조작 검사 끝

        [UnityTest] // 전투 배경의 스테이지 선택과 이어하기 검증
        public IEnumerator Gameplay_ShowsStageArtInCombatAndRestoresItFromDisk() // 정식 씬에서 다음 스테이지의 배경 교체 확인
        { // 스테이지별 전투 배경 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 전역 데이터와 씬 서비스의 정식 초기화
            yield return new EnterPlayMode(); // 실제 Gameplay 연결이 가능한 플레이 모드 시작
            yield return WaitForScene(SceneNames.Title); // 실제 타이틀과 저장 서비스 준비
            InitializeIsolatedProfile(); // 배경 검증 전용 저장 슬롯 생성
            var stageIds = new[] { "STAGE_PROTO_01", "STAGE_CH01_02" }; // 같은 챕터의 연속된 두 스테이지
            var expectedArt = new[] { "01-sunlit-forest-trail", "02-mistwood-marsh" }; // 각 스테이지에 사용할 원본 이름
            for (var index = 0; index < stageIds.Length; index++) // 같은 씬에서 다른 스테이지 진입 반복
            { // 개별 스테이지의 배경 확인 시작
                var database = GameServices.Data.Database; // 실제 출시 씬에서 읽는 데이터베이스
                var save = GameServices.Save.Data; // 현재 테스트용 진행과 편성
                Assert.IsTrue(StageEntry.TryCreate(database, save, stageIds[index], out var session, out var feedback), feedback); // 정식 규칙으로 신규 입장 세션 생성
                Assert.IsTrue(StageEntry.TryEnter(session, true, out feedback), feedback); // 실제 신규 도전 저장과 씬 전환
                yield return WaitForScene(SceneNames.Gameplay); // 탐험 상태와 공통 HUD 준비
                AssertStageArt(expectedArt[index]); // 첫 탐험 방에서 현재 스테이지 그림 표시
                var stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 실제 씬의 방 진행 상태
                MoveThroughHudToBattle(stage); // 정식 이동 버튼으로 전투 방 진입
                AssertStageArt(expectedArt[index]); // 전투에서도 같은 스테이지 그림 확인
            } // 개별 스테이지의 배경 확인 끝

            yield return ResumeFromDisk(); // 타이틀과 허브에서 저장된 두 번째 전투 이어하기
            AssertStageArt("02-mistwood-marsh"); // 저장된 스테이지에 고정된 배경 복원
            yield return new ExitPlayMode(); // 전투 배경 씬 검사 종료
        } // 스테이지별 전투 배경 검사 끝

        private static void AssertStageArt(string expected) // 활성화된 스테이지 배경의 실제 화면 속성 확인
        { // 배경 이미지 검사 시작
            var background = GameObject.Find("BattleBackground"); // 정식 씬에서 보이는 탐험·전투 그림
            Assert.IsNotNull(background, "스테이지 배경이 표시되어야 합니다."); // 그림 오브젝트나 활성화가 누락된 경우 검출
            var art = background.GetComponent<Image>(); // UI에 실제로 출력할 그림
            Assert.IsNotNull(art.sprite); // 스테이지 에셋에 연결된 그림 확인
            Assert.AreEqual(expected, art.sprite.name); // 정해진 스테이지 그림의 정확한 선택
            Assert.IsFalse(art.raycastTarget); // 뒤쪽 그림의 보드 조작 방해 방지
            Canvas.ForceUpdateCanvases(); // 화면비를 적용한 영역 계산 완료
            var canvasRect = ((RectTransform)art.transform.root).rect; // Gameplay 전체 캔버스 영역
            var artRect = art.rectTransform.rect; // 배경이 실제로 차지하는 영역
            Assert.That(artRect.width, Is.GreaterThanOrEqualTo(canvasRect.width - 0.1f)); // 화면 가로 폭을 빈틈없이 채움
            Assert.That(artRect.height, Is.GreaterThanOrEqualTo(canvasRect.height - 0.1f)); // 화면 세로 폭을 빈틈없이 채움
            Assert.AreEqual(art.sprite.rect.width / art.sprite.rect.height, artRect.width / artRect.height, 0.001f); // 원본 가로세로 비율 유지
        } // 배경 이미지 검사 끝

        [UnityTest] // 처치 시 적 배치와 공격 대상 연결의 실제 씬 검증
        public IEnumerator Gameplay_RemovesDefeatedEnemyFromStripAndCentersSurvivors() // 가운데 적을 처치한 뒤 빈자리와 클릭 확인
        { // 적 제거와 재배치 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 정식 씬 흐름 초기화
            yield return new EnterPlayMode(); // 실제 게임 실행
            yield return WaitForScene(SceneNames.Title); // 전역 서비스 시작 대기
            InitializeIsolatedProfile(); // 사용자의 저장을 격리하는 테스트 프로필
            var database = GameServices.Data.Database; // 정식 스테이지와 적 데이터
            Assert.IsTrue(StageEntry.TryCreate(database, GameServices.Save.Data, "STAGE_PROTO_01", out var session, out var feedback), feedback); // 새 도전 생성
            foreach (var room in session.map.rooms) // 먼저 만날 전투의 인원수 고정
            { // 전투 후보 설정 시작
                if (room.IsBattle) room.enemyIds = new List<string> { "EN001", "EN002", "EN003" }; // 첫 전투에 서로 다른 세 적 등장
            } // 전투 후보 설정 끝
            Assert.IsTrue(StageEntry.TryEnter(session, true, out feedback), feedback); // 정식 Gameplay 씬 진입
            yield return WaitForScene(SceneNames.Gameplay); // 공통 HUD 초기화 대기
            var hud = Object.FindFirstObjectByType<GameplayUIController>(); // 실제 씬의 방·전투 제어
            MoveThroughHudToBattle(hud.Stage); // 실제 연결 방향 버튼으로 적에게 이동

            var left = (RectTransform)GameObject.Find("EnemySlot1").transform; // 첫 번째 적의 클릭 영역
            var middle = GameObject.Find("EnemySlot2"); // 처치해서 숨길 가운데 적 카드
            var right = (RectTransform)GameObject.Find("EnemySlot3").transform; // 재배치될 오른쪽 적의 클릭 영역
            var startingSpan = right.anchoredPosition.x - left.anchoredPosition.x; // 세 적이 차지한 가로 간격
            var battleField = typeof(GameplayUIController).GetField("battleManager", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); // 기존 정식 전투의 상태 조정용 참조
            var encounter = ((BattleManager)battleField.GetValue(hud)).Encounter; // 현재 화면이 갱신하는 실제 조우
            middle.GetComponent<Button>().onClick.Invoke(); // 제거할 적을 먼저 공격 대상으로 선택
            Assert.AreEqual(1, encounter.TargetIndex); // 삭제 전 클릭과 적 번호 연결 확인
            encounter.ApplyEnemyStatus(1, BattleStatusKind.DamageOverTime, 1000m, 1); // 다음 턴에 두 번째 적만 처치할 지속 피해
            ClickGameplay("GameplayBattlePass"); // 이벤트와 화면 갱신이 이어지는 실제 턴 넘기기

            Assert.IsFalse(encounter.IsEnemyAlive(1)); // 실제 전투에서 처치가 반영됐는지 확인
            Assert.IsFalse(middle.activeInHierarchy, "처치된 적의 초상과 클릭 영역이 사라져야 합니다."); // 사망 카드 숨김 확인
            Assert.That(left.anchoredPosition.x, Is.LessThan(right.anchoredPosition.x)); // 남은 두 적의 기존 좌우 순서 유지
            Assert.That(right.anchoredPosition.x - left.anchoredPosition.x, Is.LessThan(startingSpan)); // 빈자리가 빠져 줄어든 간격
            Assert.AreEqual(0f, left.anchoredPosition.x + right.anchoredPosition.x, 0.001f); // 남은 적 줄을 화면 중앙에 정렬
            right.GetComponent<Button>().onClick.Invoke(); // 안쪽으로 당겨진 적의 버튼 선택
            Assert.AreEqual(2, encounter.TargetIndex); // 이동한 버튼의 실제 공격 대상 유지
            yield return new ExitPlayMode(); // 실제 씬 검증 종료
        } // 적 제거와 재배치 검사 끝

        [UnityTest] // 정식 씬의 행동력 위치와 조작 불가 안내 검증
        public IEnumerator Gameplay_CentersTwentyActionPointsAndGuidesLockedBoard() // 실제 탐험에서 전투와 잠금으로 전환
        { // 행동력과 잠금 안내 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 게임과 같은 Boot 진입
            yield return new EnterPlayMode(); // 실제 게임 서비스 초기화
            yield return WaitForScene(SceneNames.Title); // 초기화 완료까지 대기
            InitializeIsolatedProfile(); // 진행 저장이 분리된 검증용 프로필
            Assert.IsTrue(StageEntry.TryCreate(GameServices.Data.Database, GameServices.Save.Data, "STAGE_PROTO_01", out var session, out var feedback), feedback); // 첫 스테이지의 정식 세션 생성
            Assert.IsTrue(StageEntry.TryEnter(session, true, out feedback), feedback); // 실제 씬으로 새 도전 입장
            yield return WaitForScene(SceneNames.Gameplay); // 탐험 화면과 공통 HUD 준비
            var board = (RectTransform)GameObject.Find("Board").transform; // 보석이 놓이는 실제 퍼즐판
            var actionBar = (RectTransform)GameObject.Find("ActionPoints").transform; // 행동력 표시 영역
            var overlay = GameObject.Find("BoardLock"); // 잠긴 보드를 덮는 회색 화면
            Assert.IsNotNull(overlay, "탐험에서는 다음 행동을 표시하는 회색 화면이 필요합니다."); // 탐험의 회색 안내 표시 확인
            Assert.AreEqual(board.position.x, actionBar.position.x, 0.1f); // 실제 보드 가운데와 행동력 표시 정렬
            var lockArt = overlay.GetComponent<Image>(); // 보드 위에 적용한 반투명 가림막 그림
            Assert.AreEqual("board_lock_frosted", lockArt.sprite.name); // 새 회색 가림막 이미지 연결
            Assert.That(lockArt.color.a, Is.InRange(0.1f, 0.9f)); // 가림막의 투명도와 안내 대비 유지
            Assert.IsTrue(lockArt.raycastTarget); // 안내 중 입력 차단 유지
            Assert.That(overlay.GetComponentInChildren<TMP_Text>().text, Does.Contain("이동할 방")); // 잠긴 이유와 다음 이동 안내

            var stage = Object.FindFirstObjectByType<GameplayUIController>().Stage; // 정식 배치와 현재 상태
            MoveThroughHudToBattle(stage); // 실제 방 이동 버튼으로 전투 진입
            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 실제 보드와 턴 규칙
            Assert.IsTrue(puzzle.CanAct); // 전투 첫 플레이어 입력 확인
            Assert.IsNull(GameObject.Find("BoardLock"), "조작할 수 있을 때는 보석판이 보여야 합니다."); // 퍼즐판과 입력 재개 확인
            puzzle.SetBaseActionPoints(18); // 다음 턴에 적용할 높은 기본값
            puzzle.ReserveActionPoints(3); // 최대치를 넘는 일반 보너스 예약
            ClickGameplay("GameplayBattlePass"); // 실제 턴 전환으로 보너스 적용
            Assert.AreEqual(20, puzzle.ActionPointLimit); // 보드 조작에도 최대 행동력 적용
            Canvas.ForceUpdateCanvases(); // 20개 표시의 레이아웃 폭 확정
            Assert.AreEqual("20 / 20", actionBar.Find("Value").GetComponent<TMP_Text>().text); // 행동력 값의 실제 화면 표시
            Assert.AreEqual(20, actionBar.Find("Chips").childCount); // 최대 행동력에 해당하는 표시 개수
            Assert.That(actionBar.position.y, Is.GreaterThan(board.TransformPoint(0f, board.rect.yMax, 0f).y)); // 보석 영역 위쪽의 행동력 표시
            Assert.That(actionBar.rect.width * actionBar.lossyScale.x, Is.LessThan(board.rect.width * board.lossyScale.x)); // 최대 칩 줄이 보드 가로 폭 안에 유지
            puzzle.LockTurnInput(); // 전투 중 일시적으로 퍼즐 입력을 닫는 실제 동작
            Assert.IsNotNull(GameObject.Find("BoardLock"), "입력이 잠기면 회색 안내가 다시 보여야 합니다."); // 전투 중 잠금 화면과 이벤트 연결 확인
            yield return new ExitPlayMode(); // 실제 Gameplay 씬 테스트 종료
        } // 행동력과 잠금 안내 검사 끝

        [UnityTest] // 랜덤 지도 연결 순서와 무관한 탐험 버튼 검증
        public IEnumerator Gameplay_FixesDirectionSlotsAndHidesUnvisitedRoomDetails() // 화살표 전환과 정사각형 미니맵 확인
        { // 방향과 미니맵 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 정식 데이터와 씬 서비스 초기화
            yield return new EnterPlayMode(); // 화면 버튼이 동작하는 플레이 모드 시작
            yield return WaitForScene(SceneNames.Title); // 타이틀과 저장 준비
            InitializeIsolatedProfile(); // 격리된 탐험 저장 초기화
            Assert.IsTrue(StageEntry.TryCreate(GameServices.Data.Database, GameServices.Save.Data, "STAGE_PROTO_01", out var session, out var feedback), feedback); // 정식 스테이지 세션 생성
            session.map.rooms = new List<RoomData> // 오른쪽 방을 먼저 저장한 재현용 지도
            { // 지도 방 배치 시작
                new RoomData { roomId = 0, roomType = RoomType.Empty, connectedRoomIds = new List<int> { 1, 2, 3 } }, // 출발점에서 우·좌·상 순서 저장
                new RoomData { roomId = 1, x = 1, roomType = RoomType.Empty, connectedRoomIds = new List<int> { 0, 4 } }, // 왼쪽으로 복귀하거나 아래로 진행
                new RoomData { roomId = 2, x = -1, roomType = RoomType.Shop, connectedRoomIds = new List<int> { 0 } }, // 목적지에 도착하기 전 상점 숨김
                new RoomData { roomId = 3, y = 1, roomType = RoomType.Battle, connectedRoomIds = new List<int> { 0 } }, // 목적지에 도착하기 전 전투 숨김
                new RoomData { roomId = 4, x = 1, y = -1, roomType = RoomType.Empty, connectedRoomIds = new List<int> { 1 } } // 아래 방향으로만 도달하는 방
            }; // 지도 방 배치 끝
            Assert.IsTrue(StageEntry.TryEnter(session, true, out feedback), feedback); // 조립된 정식 탐험 화면 열기
            yield return WaitForScene(SceneNames.Gameplay); // 실제 방향 버튼 초기화

            var left = (RectTransform)GameObject.Find("GameplayMove1").transform; // 고정된 왼쪽 방향 자리
            var up = (RectTransform)GameObject.Find("GameplayMove2").transform; // 고정된 가운데 방향 자리
            var right = (RectTransform)GameObject.Find("GameplayMove3").transform; // 고정된 오른쪽 방향 자리
            Assert.That(left.anchoredPosition.x, Is.LessThan(up.anchoredPosition.x)); // 좌·중 순서 확인
            Assert.That(up.anchoredPosition.x, Is.LessThan(right.anchoredPosition.x)); // 중·우 순서 확인
            foreach (var button in new[] { left, up, right }) // 세 이동 방향의 공개 정보 검사
            { // 방향 아이콘 검사 시작
                Assert.IsNotNull(button.Find("MoveArrow")?.GetComponent<Image>()?.sprite, "이동 버튼은 화살표 이미지로 표시합니다."); // 방 유형 대신 화살표 에셋 적용
                Assert.IsEmpty(button.GetComponentInChildren<TMP_Text>()?.text ?? ""); // 연결된 방 유형과 상세 정보 숨김
            } // 방향 아이콘 검사 끝
            var minimap = (RectTransform)GameObject.Find("GameplayMinimap").transform; // 우측 상단 정사각형 지도
            Assert.AreEqual(minimap.rect.width, minimap.rect.height, 0.1f); // 미니맵의 정사각형 크기
            Assert.AreEqual(132f * 1.4f, minimap.rect.width, 0.1f); // 기존 미니맵의 1.4배 크기
            Assert.AreEqual(Vector2.one, minimap.anchorMax); // 화면 오른쪽 위 고정
            var mapGraphic = minimap.GetComponentInChildren<GameplayMinimapView>(); // 실제 미니맵 도형을 그리는 컴포넌트
            Assert.IsNotNull(mapGraphic.GetComponent<CanvasRenderer>()); // 실제 씬에 저장된 미니맵 렌더러 확인
            Assert.AreEqual(4, MapVertexCount(mapGraphic)); // 미방문 방은 숨기고 현재 방의 사각형 하나만 그림
            Assert.IsNull(GameObject.Find("GameplayMove4")); // 연결 없는 아래 방향의 버튼 숨김
            ClickGameplay("GameplayMove3"); // 목록의 첫 방을 실제 오른쪽 화살표로 선택
            Assert.AreEqual(1, session.currentRoomIndex); // 실제 지도 오른쪽 방으로 이동
            Assert.AreEqual(12, MapVertexCount(mapGraphic)); // 두 방과 실제로 방문한 연결 한 개만 표시
            var down = (RectTransform)GameObject.Find("GameplayMove4").transform; // 다음 방에서 연결된 아래 방향
            Assert.AreEqual(up.anchoredPosition.x, down.anchoredPosition.x, 0.1f); // 아래 방향은 가운데 열 유지
            Assert.That(down.anchoredPosition.y, Is.LessThan(up.anchoredPosition.y)); // 기존 방향 자리와 분리
            ClickGameplay("GameplayMove4"); // 오래된 4방향 맵에서도 아래 연결 이동
            Assert.AreEqual(4, session.currentRoomIndex); // 아래 방에 실제 도착
            yield return new ExitPlayMode(); // 탐험 UI 씬 검증 종료
        } // 방향과 미니맵 검사 끝

        [UnityTest] // 출시 씬의 Drive 보석 그림과 독립 선택 효과 검증
        public IEnumerator Gameplay_DisplaysDriveArtworkAndSelectionEffect() // Drive 그림이 실제 보석 연결에 반응하는지 확인
        { // 게임 에셋 표시 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 실제 리소스 초기화 시작
            yield return new EnterPlayMode(); // 정식 게임 서비스 준비
            yield return WaitForScene(SceneNames.Title); // 타이틀 씬의 새 게임 버튼 준비
            var newGame = GameObject.Find("NewGameButton").GetComponent<Button>(); // 새 디자인을 표시하는 실제 버튼
            Assert.AreEqual("primary-button", ((Image)newGame.targetGraphic).sprite.name); // Drive 버튼 이미지가 기본 진입 화면에 연결
            InitializeIsolatedProfile(); // 플레이어 저장과 분리한 검증 슬롯
            var database = GameServices.Data.Database; // 실제 정식 게임의 에셋 묶음
            Assert.IsTrue(StageEntry.TryCreate(database, GameServices.Save.Data, "STAGE_PROTO_01", out var session, out var feedback), feedback); // 첫 스테이지 진입 준비
            Assert.IsTrue(StageEntry.TryEnter(session, true, out feedback), feedback); // 정식 전투·탐험 씬 열기
            yield return WaitForScene(SceneNames.Gameplay); // 공통 전투 화면 초기화
            var hud = Object.FindFirstObjectByType<GameplayUIController>(); // 실제 전투 화면 연결
            MoveThroughHudToBattle(hud.Stage); // 실제 화살표 버튼으로 전투 진입
            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 실제 보석과 선택 처리를 실행하는 보드
            var position = new BoardPosition(0, 0); // 연결을 시작할 첫 칸
            var gem = puzzle.Board[position].ToString().ToLowerInvariant(); // 첫 칸의 실제 보석 종류
            var cell = GameObject.Find("Board").transform.Find("Cell 0,0"); // 퍼즐판에서 첫 보석을 렌더하는 오브젝트
            Assert.AreEqual($"gem_{gem}_base", cell.Find("Icon").GetComponent<Image>().sprite.name); // 종류에 맞는 Drive 기본 보석 그림
            var impact = cell.Find("Outline").GetComponent<Image>(); // 별도로 그리는 선택 효과 레이어
            Assert.IsFalse(impact.enabled); // 선택하기 전 효과 숨김
            Assert.IsTrue(puzzle.BeginConnection(position)); // 실제 보드 입력으로 첫 보석 선택
            Assert.IsTrue(impact.enabled); // 해당 칸에서 효과만 켜짐
            Assert.AreEqual($"gem_{gem}_selection", impact.sprite.name); // 기본 보석과 다른 선택용 투명 이미지 사용
            puzzle.EndConnection(true); // 실제 보드 밖 놓기로 입력 취소
            Assert.IsFalse(impact.enabled); // 선택이 풀리면 효과 숨김
            var view = GameObject.Find("Board").GetComponent<BoardView>(); // 실제 퍼즐판 보석 표현 컴포넌트
            var enhanced = cell.Find("SpecialRing").GetComponent<Image>(); // 일반 보석 위에 겹치는 강화 전용 이미지
            Assert.IsFalse(enhanced.enabled); // 일반 보석에는 강화 표시 없음
            puzzle.Board.SetSpecial(position, true); // 실제 보석의 강화 상태 설정
            view.Render(puzzle.Board, database.GetGem); // 현재 상태로 보석판 다시 표시
            Assert.IsTrue(enhanced.enabled); // 강화 보석이 된 칸에만 그림 표시
            Assert.AreEqual("gem_enhanced_frame", enhanced.sprite.name); // 별도로 제작한 금빛 프레임 연결
            puzzle.Board.SetSpecial(position, false); // 다시 보통 보석 상태로 복원
            view.Render(puzzle.Board, database.GetGem); // 일반 상태의 테두리 숨김 확인
            Assert.IsFalse(enhanced.enabled); // 상태가 없어졌을 때 기존 표시 제거
            var card = (RectTransform)GameObject.Find("BoardCard").transform; // 보석판과 배경의 공통 좌표 기준
            var frame = card.Find("Body").GetComponent<Image>(); // 실제 퍼즐판의 장식 프레임
            var board = (RectTransform)cell.parent; // 끝줄과 끝 칸을 포함한 전체 보석판
            Assert.AreEqual("board-shell", frame.sprite.name); // 정식 전투에 연결된 Drive 프레임 확인
            Assert.AreEqual(Image.Type.Sliced, frame.type); // 프레임 모서리가 보드 크기에 따라 늘어나지 않는 설정
            Assert.That(frame.rectTransform.rect.width, Is.GreaterThan(card.rect.width)); // 프레임 그림 가로 확장
            Assert.That(frame.rectTransform.rect.height, Is.GreaterThan(card.rect.height)); // 프레임 그림 세로 확장
            var border = frame.sprite.border / (frame.pixelsPerUnit * frame.pixelsPerUnitMultiplier); // 화면 크기 기준의 각 테두리 두께
            var min = frame.rectTransform.rect.min + new Vector2(border.x, border.y); // 테두리 안쪽의 왼쪽 아래 좌표
            var max = frame.rectTransform.rect.max - new Vector2(border.z, border.w); // 테두리 안쪽의 오른쪽 위 좌표
            Assert.That(min.x, Is.LessThan(board.rect.xMin)); // 가장 왼쪽 보석을 감싸는 내부 여유
            Assert.That(min.y, Is.LessThan(board.rect.yMin)); // 가장 아래 보석을 감싸는 내부 여유
            Assert.That(max.x, Is.GreaterThan(board.rect.xMax)); // 가장 오른쪽 보석을 감싸는 내부 여유
            Assert.That(max.y, Is.GreaterThan(board.rect.yMax)); // 가장 위의 보석을 감싸는 내부 여유
            yield return new ExitPlayMode(); // 두 정식 씬의 에셋 적용 검증 종료
        } // 게임 에셋 표시 검사 끝

        [UnityTest] // 정식 전투 씬의 턴 숫자와 세로 피버 패널 검증
        public IEnumerator Gameplay_ShowsTurnSpritesAndFillsFeverUpward() // 턴 변경과 보석 경로의 피버 충전 재현
        { // 전투 진행 HUD 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 정식 서비스 초기화 씬
            yield return new EnterPlayMode(); // 실제 게임 실행 시작
            yield return WaitForScene(SceneNames.Title); // 타이틀과 데이터 준비 대기
            InitializeIsolatedProfile(); // 검증 중 실제 플레이어 저장 보호
            GameServices.Save.Settings.reduceMotion = false; // 충전 완료와 피버 발동 사이의 낙하 연출 확인
            Assert.IsTrue(StageEntry.TryCreate(GameServices.Data.Database, GameServices.Save.Data, "STAGE_PROTO_01", out var session, out var feedback), feedback); // 첫 스테이지 세션 구성
            session.tempCurrency = 37; // 공용 숫자 이미지의 두 자리 재화 검증값
            foreach (var room in session.map.rooms) // 피버 소모까지 반복할 전투 상대 지정
            { // 검증 전투 상대 설정 시작
                if (room.IsBattle) room.enemyIds = new List<string> { "EN001" }; // 전투 종료 없이 턴을 넘길 단일 적
            } // 검증 전투 상대 설정 끝
            Assert.IsTrue(StageEntry.TryEnter(session, true, out feedback), feedback); // 정식 Gameplay 씬 열기
            yield return WaitForScene(SceneNames.Gameplay); // 최초 탐험 상태 준비
            Assert.IsNull(GameObject.Find("GameplayTurnPanel")); // 이동 화면에서는 전투 턴 표시 숨김
            var hud = Object.FindFirstObjectByType<GameplayUIController>(); // 실제 전투 상태와 HUD
            MoveThroughHudToBattle(hud.Stage); // 실제 이동 버튼으로 전투 시작

            var header = GameObject.Find("GameplayHeader").transform; // 빨간 영역의 상단 HUD 부모
            var turn = header.Find("GameplayTurnPanel"); // 실제 전투 턴 패널
            Assert.IsNotNull(turn, "전투 턴은 상단 중앙 패널에 표시합니다."); // 상단 패널 연결 확인
            Assert.IsTrue(turn.gameObject.activeInHierarchy); // 전투 상태에서 패널 노출
            Assert.AreEqual(0f, ((RectTransform)turn).anchoredPosition.x, 0.1f); // 상단 중앙의 턴 패널
            var digits = turn.Find("Digits"); // 숫자 이미지가 배치되는 영역
            Assert.AreEqual("TurnDigit1", digits.GetComponentInChildren<Image>().sprite.name); // 텍스트와 별개인 첫 턴 숫자 스프라이트
            Assert.IsNull(header.Find("GameplayObjective")); // 일반 상단 화면의 내부 스테이지 정보 제거
            var currency = header.Find("GameplayCurrencyValue").GetComponentsInChildren<Image>(); // 재화에 실제로 표시되는 숫자 그림
            Assert.AreEqual(2, currency.Length); // 현재 재화의 두 자리 수
            Assert.AreEqual("TurnDigit3", currency[0].sprite.name); // 공용 숫자 이미지로 표시한 십의 자리
            Assert.AreEqual("TurnDigit7", currency[1].sprite.name); // 공용 숫자 이미지로 표시한 일의 자리

            var boardCard = GameObject.Find("BoardCard").transform; // 파란 영역 바로 왼쪽의 보드
            var fever = (RectTransform)boardCard.Find("GameplayFeverPanel"); // 보드 오른쪽 세로형 피버 패널
            Assert.IsNotNull(fever, "피버는 퍼즐판 오른쪽에 표시합니다."); // 정식 피버 패널 연결 확인
            Assert.That(fever.anchoredPosition.x, Is.GreaterThan(((RectTransform)boardCard).rect.xMax)); // 보드의 오른쪽 위치
            var fill = (RectTransform)fever.Find("FeverGauge/Fill"); // 세로 피버 게이지 채움 영역
            var spectrum = fill.Find("FeverSpectrum"); // 막대의 무지개색 채움
            var edge = boardCard.parent.Find("GameplayFeverEdge"); // 화면 가장자리의 무지개 효과
            Assert.IsNotNull(spectrum, "세로 피버 채움에 무지개색이 필요합니다."); // 새 피버 막대 그래픽 확인
            Assert.IsNotNull(edge, "실제 피버 발동을 표시할 화면 가장자리 효과가 필요합니다."); // 정식 전투 화면의 피버 효과 연결
            Assert.IsFalse(edge.gameObject.activeInHierarchy); // 일반 턴에는 화면 가장자리 색 숨김
            Assert.AreEqual(new Vector2(1f, 0f), fill.anchorMax); // 처음에는 높이만 비어 있는 게이지
            Assert.AreEqual(Vector2.zero, fill.anchorMin); // 세로 게이지의 아래쪽 고정점

            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 전투와 연결된 보석판
            var a = new BoardPosition(0, 0); // 테스트 경로의 첫 칸
            var b = new BoardPosition(0, 1); // 실제 가로로 이어지는 두 번째 칸
            puzzle.Board[a] = GemType.Heal; // 적을 처치하지 않는 회복 경로 준비
            puzzle.Board[b] = GemType.Heal; // 실제 피버 10을 쌓는 회복 보석 두 개
            Assert.IsTrue(puzzle.BeginConnection(a)); // 실제 보드 조작 시작
            Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(b)); // 두 칸을 연결해 유효 경로 작성
            puzzle.EndConnection(false); // 실제 경로 확정과 애니메이션 실행
            var deadline = Time.realtimeSinceStartup + 10f; // 보석 처리 및 다음 턴 대기 상한
            while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) yield return null; // 낙하·보충과 전투 턴 전환 대기
            Assert.AreEqual(10, puzzle.FeverGauge); // 2개 보석을 확정해 충전한 게이지 수치
            Assert.AreEqual(1f, fill.anchorMax.x, 0.001f); // 게이지 너비 유지
            Assert.AreEqual(0.10f, fill.anchorMax.y, 0.001f); // 피버 충전이 아래에서 위로 10% 증가
            Assert.AreEqual("TurnDigit2", digits.GetComponentInChildren<Image>().sprite.name); // 전투 진행에 따라 두 번째 턴 숫자 교체
            var feverDigits = fever.Find("FeverValue").GetComponentsInChildren<Image>(); // 실제 충전량에 적용한 공용 숫자 그림
            Assert.AreEqual(2, feverDigits.Length); // 충전량 10의 두 자리 표시
            Assert.AreEqual("TurnDigit1", feverDigits[0].sprite.name); // 피버에도 같은 숫자 아틀라스 적용
            Assert.AreEqual("TurnDigit0", feverDigits[1].sprite.name); // 피버의 일의 자리 확인
            Assert.IsTrue(spectrum.gameObject.activeInHierarchy); // 충전된 세로 막대에 무지개색 표시
            Assert.IsFalse(edge.gameObject.activeInHierarchy); // 아직 발동하지 않은 화면 가장자리 숨김

            puzzle.SetBaseActionPoints(20); // 한 경로로 피버 최대치에 도달할 다음 턴 준비
            ClickGameplay("GameplayBattlePass"); // 정식 입력으로 남은 플레이어 턴 넘김
            for (var index = 0; index < 18; index++) // 90 이상을 충전할 인접한 회복 보석 경로
            { // 긴 경로 연결 시작
                var position = index < 12 ? new BoardPosition(0, index) : new BoardPosition(1, 23 - index); // 첫 줄과 돌아오는 두 번째 줄 연결
                puzzle.Board[position] = GemType.Heal; // 적을 공격하지 않는 검증용 보석 종류
                puzzle.Board.SetSpecial(position, false); // 피버 충전 경로의 강화 여부 고정
                if (index == 0) Assert.IsTrue(puzzle.BeginConnection(position)); // 첫 보석 선택
                else Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(position)); // 정식 드래그 검사를 거쳐 다음 보석 연결
            } // 긴 경로 연결 끝
            puzzle.EndConnection(false); // 게이지를 최대치로 채우는 실제 경로 확정
            Assert.AreEqual(100, puzzle.FeverGauge); // 피버 발동 대기까지 충전 확인
            Assert.AreEqual(0, puzzle.FeverTurnsRemaining); // 보충 전에는 다음 플레이어 턴으로 전환하지 않음
            Assert.IsFalse(edge.gameObject.activeInHierarchy); // 충전 완료 상태에서는 화면 효과를 아직 숨김
            deadline = Time.realtimeSinceStartup + 10f; // 긴 경로의 제거와 보충을 기다릴 상한
            while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) yield return null; // 다음 플레이어 턴 및 실제 피버 발동 대기
            Assert.AreEqual(2, puzzle.FeverTurnsRemaining); // 피버가 열린 첫 턴 확인
            Assert.IsTrue(edge.gameObject.activeInHierarchy); // 피버 발동과 동시에 나타나는 화면 무지개 효과
            Assert.IsFalse(edge.GetComponent<Graphic>().raycastTarget); // 가장자리 효과에서 퍼즐과 HUD 입력 방해 방지
            ClickGameplay("GameplayBattlePass"); // 피버의 첫 턴 소비
            Assert.IsTrue(edge.gameObject.activeInHierarchy); // 남은 피버 턴에도 효과 표시
            ClickGameplay("GameplayBattlePass"); // 피버의 마지막 턴 소비
            Assert.AreEqual(0, puzzle.FeverTurnsRemaining); // 피버 종료 확인
            Assert.IsFalse(edge.gameObject.activeInHierarchy); // 일반 턴으로 돌아오면 화면 효과 숨김
            Assert.IsFalse(spectrum.gameObject.activeInHierarchy); // 초기화된 세로 게이지의 무지개 채움 숨김
            yield return new ExitPlayMode(); // 정식 씬 패널 확인 종료
        } // 전투 진행 HUD 검사 끝

        [UnityTest] // 정식 씬의 F5 입력과 개발 정보 표시 확인
        public IEnumerator Gameplay_F5TogglesDebugInfoAndTracksCurrentRoom() // 일반 화면과 개발자 창의 전환 확인
        { // F5 디버그 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 게임의 정식 초기화
            yield return new EnterPlayMode(); // 실제 키보드 입력과 씬 실행
            yield return WaitForScene(SceneNames.Title); // 전역 게임 서비스 준비
            InitializeIsolatedProfile(); // 검증 전용 플레이어 저장
            Assert.IsTrue(StageEntry.TryCreate(GameServices.Data.Database, GameServices.Save.Data, "STAGE_PROTO_01", out var session, out var feedback), feedback); // 첫 스테이지의 실제 진행 준비
            Assert.IsTrue(StageEntry.TryEnter(session, true, out feedback), feedback); // 정식 Gameplay 씬 진입
            yield return WaitForScene(SceneNames.Gameplay); // 기본 탐험 화면 초기화

            var header = GameObject.Find("GameplayHeader").transform; // 기존 스테이지 정보가 있던 왼쪽 헤더
            Assert.IsNull(header.Find("GameplayObjective"), "기본 화면에 내부 스테이지와 방 문구가 없어야 합니다."); // 기존 좌상단 개발 문구 제거
            Assert.IsNull(GameObject.Find("GameplayDebugPanel")); // 새 도전에 들어갈 때 디버그 창 숨김
            var hud = Object.FindFirstObjectByType<GameplayUIController>(); // 실제 스테이지 진행 관리자
            var originalInputSettings = InputSystem.settings; // 테스트가 끝나면 복원할 입력 설정
            var originalHideFlags = originalInputSettings.hideFlags; // 입력 시스템의 기본 설정 수명 정책
            var testInputSettings = Object.Instantiate(originalInputSettings); // 입력 설정 에셋을 보호할 복사본
            Keyboard keyboard = null; // 테스트가 소유한 가상 키보드
            try // 테스트 중 실패해도 입력 장치 정리
            { // 디버그 창 입력 검증 시작
                testInputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; // 창 포커스 검사 생략
                testInputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; // 배치 모드 키보드 입력의 게임 전달
                if (originalHideFlags == HideFlags.HideAndDontSave) originalInputSettings.hideFlags = HideFlags.DontSave; // 임시 기본 설정의 교체 중 자동 제거 방지
                testInputSettings.hideFlags = HideFlags.DontSave; // 테스트 정리에서 설정 복사본 제거
                InputSystem.settings = testInputSettings; // 테스트 동안만 가상 입력 설정 적용
                keyboard = InputSystem.AddDevice<Keyboard>(); // F5 이벤트를 보낼 테스트 키보드
                UpdateGameplayKeyboard(hud, keyboard, new KeyboardState(Key.F5)); // 가상 F5 상태로 실제 단축키 처리 호출
                var panel = GameObject.Find("GameplayDebugPanel"); // F5로 연 개발자 창
                Assert.IsNotNull(panel, "F5를 누르면 개발자 창이 열려야 합니다."); // 실제 입력 단축키 확인
                var rect = (RectTransform)panel.transform; // 디버그 창의 화면 기준 위치
                Assert.AreEqual(new Vector2(0f, 1f), rect.anchorMin); // 왼쪽 상단 고정점
                Assert.AreEqual(rect.anchorMin, rect.anchorMax); // 화면 크기와 무관한 같은 기준점
                var details = rect.Find("DebugDetails").GetComponent<TMP_Text>(); // 실제로 표시하는 개발 정보
                Assert.That(details.text, Does.Contain(session.stageId)); // 숨겨진 스테이지 식별자 확인
                Assert.That(details.text, Does.Contain("방 1")); // 최초 탐험의 현재 위치 확인
                Assert.That(details.text, Does.Contain("맵 시드")); // 스테이지 재현 정보 표시
                UpdateGameplayKeyboard(hud, keyboard, new KeyboardState(Key.F5)); // 다음 입력 프레임까지 F5 누름 유지
                Assert.IsTrue(panel.activeInHierarchy); // 키를 계속 눌렀을 때 중복 전환 방지
                UpdateGameplayKeyboard(hud, keyboard, new KeyboardState()); // F5를 뗀 상태에서 토글 유지 확인
                Assert.IsTrue(panel.activeInHierarchy); // 키를 뗄 때 창이 닫히지 않는지 확인
                MoveThroughHudToBattle(hud.Stage); // 이동 버튼을 눌러 실제 방으로 이동
                Assert.That(details.text, Does.Contain("전투 턴 1")); // 창을 연 상태로 전투에 들어갈 때 새 정보 갱신
                Assert.That(details.text, Does.Contain("보드 시드")); // 실제 전투의 퍼즐판 재현 정보 표시
                UpdateGameplayKeyboard(hud, keyboard, new KeyboardState(Key.F5)); // F5를 한 번 더 눌러 닫기
                Assert.IsFalse(panel.activeInHierarchy); // 일반 전투 화면으로 복귀
            } // 디버그 창 입력 검증 끝
            finally // 테스트 입력의 원래 환경 복원
            { // 테스트 입력 정리 시작
                if (keyboard != null) InputSystem.RemoveDevice(keyboard); // 테스트 전용 키보드 제거
                InputSystem.settings = originalInputSettings; // 프로젝트의 입력 설정 복원
                originalInputSettings.hideFlags = originalHideFlags; // 원래 설정의 수명 정책 복원
                Object.Destroy(testInputSettings); // 임시 입력 설정 제거
            } // 테스트 입력 정리 끝
            yield return new ExitPlayMode(); // 정식 씬의 F5 검증 종료
        } // F5 디버그 검사 끝

        private static void UpdateGameplayKeyboard(GameplayUIController hud, Keyboard keyboard, KeyboardState state) // 창 포커스 없이 실제 단축키 처리 검증
        { // 가상 키보드 프레임 시작
            InputSystem.QueueStateEvent(keyboard, state); // 가상 키보드의 누름 또는 뗌 이벤트 예약
            InputSystem.Update(); // 예약한 이벤트를 게임 입력 프레임에 반영
            keyboard.MakeCurrent(); // 게임이 조회하는 현재 키보드 지정
            var update = typeof(GameplayUIController).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); // 게임이 매 프레임 실행하는 메서드
            update.Invoke(hud, null); // 가상 입력 프레임의 실제 F5 처리 실행
        } // 가상 키보드 프레임 끝

        [UnityTest] // 정식 씬에서 무지개 선택 UI와 일곱 개 경로 검증
        public IEnumerator Gameplay_RainbowChoicesAndSevenGemSpawn() // 서로 다른 두 스킬 선택과 무지개 보석 생성
        { // 무지개 보석 실사용 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 정식 서비스 초기화 시작
            yield return new EnterPlayMode(); // 실제 게임 씬 실행
            yield return WaitForScene(SceneNames.Title); // 타이틀과 카탈로그 준비
            InitializeIsolatedProfile(); // 기존 사용자 저장과 분리한 테스트 데이터
            var database = GameServices.Data.Database; // 실제 게임 보석과 스테이지 데이터
            Assert.IsTrue(StageEntry.TryCreate(database, GameServices.Save.Data, "STAGE_PROTO_01", out var session, out var feedback), feedback); // 첫 스테이지 신규 생성
            Assert.IsTrue(StageEntry.TryEnter(session, true, out feedback), feedback); // 정식 Gameplay 진입
            yield return WaitForScene(SceneNames.Gameplay); // 첫 탐험과 선택 UI 준비
            Assert.AreEqual("CH005", session.party.passives[0].characterId); // 새 게임 기본 편성의 마법 캐릭터
            var portrait = GameObject.Find("GameplaySkill2").transform.Find("Portrait").GetComponent<Image>(); // 첫 입장의 마법 공격 슬롯 초상
            Assert.IsTrue(portrait.enabled); // 기본 편성의 마법 공격 초상 활성화
            Assert.AreEqual("CH005_HudPortrait", portrait.sprite.name); // 새로 제작한 기본 마법 공격 초상
            Assert.IsNull(GameObject.Find("GameplayRainbowSkillsPanel")); // 기본 화면의 무지개 선택 창 숨김
            ClickGameplay("GameplayRainbowSkillsOpen"); // 탐험에서 두 종류 스킬 선택 열기
            Assert.IsNotNull(GameObject.Find("GameplayRainbowSkillsPanel")); // 실제로 열린 선택 화면
            Canvas.ForceUpdateCanvases(); // 선택 카드의 화면 배치와 글자 영역 확정
            for (var index = 1; index <= 5; index++) // 클릭 스킬과 필살기 전체 확인
            { // 스킬 카드 검증 시작
                VerifyRainbowSkillCard($"GameplayRainbowClickSkill{index}", $"rainbow_click_{index}"); // 클릭 스킬별 이미지와 문구
                VerifyRainbowSkillCard($"GameplayRainbowUltimateSkill{index}", $"rainbow_ultimate_{index}"); // 필살기별 이미지와 문구
            } // 스킬 카드 검증 끝
            ClickGameplay("GameplayRainbowClickSkill5"); // 클릭 스킬의 마지막 후보 선택
            ClickGameplay("GameplayRainbowUltimateSkill3"); // 필살기 세 번째 후보의 독립 선택
            Assert.IsTrue(GameObject.Find("GameplayRainbowClickSkill5").transform.Find("Selected").gameObject.activeSelf); // 클릭 스킬 선택 표시
            Assert.IsTrue(GameObject.Find("GameplayRainbowUltimateSkill3").transform.Find("Selected").gameObject.activeSelf); // 필살기 선택 표시
            ClickGameplay("GameplayRainbowSkillsClose"); // 선택 결과를 유지한 상태로 닫기

            var hud = Object.FindFirstObjectByType<GameplayUIController>(); // 실제 스테이지 조작 서비스
            MoveThroughHudToBattle(hud.Stage); // 탐험에서 정식 전투로 이동
            Assert.AreEqual("CH005_HudPortrait", portrait.sprite.name); // 전투 중에도 기본 마법 초상 표시
            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 실제 플레이어 턴의 보드
            Assert.AreEqual(0, database.GetGem(GemType.Rainbow).SpawnWeight); // 시작과 일반 보충의 무지개 확률 0
            puzzle.SetBaseActionPoints(7); // 일곱 칸을 연결하는 검증용 기본 행동력
            ClickGameplay("GameplayBattlePass"); // 다음 턴에 설정한 행동력 적용
            const int row = 0; // 생성 후 낙하 위치가 일정한 맨 아래 줄
            for (var column = 0; column < ChainBonus.RainbowSpawnLength; column++) // 인접한 같은 속성 일곱 개 설정
            { // 검증 경로 연결 시작
                var position = new BoardPosition(row, column); // 해당 회복 보석의 좌표
                puzzle.Board[position] = GemType.Heal; // 적을 공격하지 않는 단일 속성
                puzzle.Board.SetSpecial(position, false); // 새 강화 보석 수만 비교할 보통 상태
                if (column == 0) Assert.IsTrue(puzzle.BeginConnection(position)); // 첫 회복 보석 선택
                else Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(position)); // 실제 경로 판정으로 인접 보석 추가
            } // 검증 경로 연결 끝

            Assert.AreEqual(GemType.Rainbow, puzzle.PreviewEffects().CreatedSpecial); // 놓기 전 무지개 보석 생성 예고
            puzzle.EndConnection(false); // 실제 경로 확정과 보드 낙하
            var deadline = Time.realtimeSinceStartup + 10f; // 낙하와 적 행동의 완료 제한
            while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) yield return null; // 최종 화면 갱신 대기
            Assert.IsFalse(puzzle.IsResolving); // 입력 처리 완료 확인
            var landing = new BoardPosition(row, ChainBonus.RainbowSpawnLength - 1); // 마지막 칸에 새 보석 생성
            Assert.AreEqual(GemType.Rainbow, puzzle.Board[landing]); // 보충 뒤 남은 무지개 보석
            Assert.IsFalse(puzzle.Board.IsSpecial(landing)); // 강화 금빛 표시와 별개의 보석 속성
            var cell = GameObject.Find($"Cell {landing.Row},{landing.Column}").transform; // 실제 낙하 이후 그려진 보석 칸
            Assert.AreEqual("gem_rainbow", cell.Find("Icon").GetComponent<Image>().sprite.name); // 생성 전용 무지개 이미지의 실제 연결
            var board = cell.parent.GetComponent<BoardView>(); // 실제 클릭 좌표와 렌더링을 계산하는 보드
            var boardRect = (RectTransform)board.transform; // 보드 중심을 화면 좌표로 변환하는 영역
            var (x, y) = board.Layout.CellCenter(landing); // 무지개 보석의 실제 칸 중심
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) // 실제 보드 입력 이벤트
            { // 무지개 클릭 포인터 설정 시작
                position = RectTransformUtility.WorldToScreenPoint(null, boardRect.TransformPoint(boardRect.rect.center + new Vector2(x, y))), // 실제 보석에 정확히 놓인 포인터
                button = UnityEngine.EventSystems.PointerEventData.InputButton.Left // 게임에서 사용하는 왼쪽 클릭
            }; // 무지개 클릭 포인터 설정 끝
            var input = board.GetComponent<BoardInput>(); // 플레이어와 같은 입력 진입점
            input.OnPointerDown(pointer); // 실제 마우스 누름 처리
            input.OnPointerUp(pointer); // 같은 칸에서 놓아 단독 클릭 확정
            deadline = Time.realtimeSinceStartup + 10f; // 무지개 클릭 후 보충 완료 제한
            while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) yield return null; // 클릭으로 사용한 보석 보충 대기
            Assert.AreNotEqual(GemType.Rainbow, puzzle.Board[landing]); // 클릭으로 무지개 보석 한 개 소비 확인
            yield return new ExitPlayMode(); // 정식 전투 검증 종료
        } // 무지개 보석 실사용 검사 끝

        private static void VerifyRainbowSkillCard(string name, string spriteName) // 카드의 아이콘과 문구 영역 확인
        { // 카드 콘텐츠 검사 시작
            var card = (RectTransform)GameObject.Find(name).transform; // 실제 목록에서 선택할 스킬 버튼
            var icon = card.Find("SkillIcon").GetComponent<Image>(); // 기술별로 제작한 정사각 그림
            Assert.AreEqual(spriteName, icon.sprite.name); // 실제 효과의 순서와 일치하는 이미지
            Assert.AreEqual(icon.rectTransform.rect.width, icon.rectTransform.rect.height, 0.01f); // 정사각 아이콘 화면 비율
            var description = card.Find("Description").GetComponent<TMP_Text>(); // 피해 범위와 부가 효과 문구
            description.ForceMeshUpdate(); // 렌더링에 사용하는 줄바꿈과 글자 크기 계산
            Assert.IsFalse(description.isTextOverflowing, name); // 고정된 카드 안에 설명 전체 표시
            Assert.That(description.textInfo.lineCount, Is.InRange(1, 2), name); // 설명은 최대 두 줄까지 표시
        } // 카드 콘텐츠 검사 끝

        [UnityTest] // 첫 게임의 안내와 실제 조작 및 이어하기 검증
        public IEnumerator FirstPlayGuide_FollowsRealActionsAndRestoresTheNextLesson() // 우주선부터 첫 보석 확정까지 실제 플레이
        { // 첫 플레이 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 게임의 정식 시작 경로
            yield return new EnterPlayMode(); // 실제 씬과 UI 활성화
            yield return WaitForScene(SceneNames.Title); // 타이틀 버튼 준비
            InitializeIsolatedProfile(); // 기존 진행을 격리할 검증 프로필
            ClickGameplay("NewGameButton"); // 타이틀의 실제 새 게임 요청
            ClickGameplay("YesButton"); // 검증 프로필의 새 게임 확정
            yield return WaitForScene(SceneNames.MainHub); // 우주선의 첫 안내 표시 대기
            AssertGuide("첫 인사"); // 처음 허브에 도착했을 때 리아의 방문 인사
            ClickGameplay("FirstPlayNext"); // 실제로 인사 대사를 넘기는 입력
            yield return null; // 다음 안내의 화면 갱신
            AssertGuide("행성 탐색"); // 대사 다음에 처음 할 조작 설명
            ClickGameplay("HubStageSelect"); // 우주선에서 행성 목록 열기
            yield return null; // 열린 행성 목록과 포인터 배치 대기
            Assert.IsNotNull(GameObject.Find("FirstPlayHand")); // 행성 선택의 실제 손 아이콘
            ClickGameplay("PlanetChoice01"); // 추천 행성을 실제로 선택
            yield return null; // 스테이지 안내 갱신 대기
            AssertGuide("스테이지 입장"); // 행성을 선택한 뒤 나타나는 입장 안내
            ClickGameplay("StageChoice01"); // 첫 번째 열린 스테이지 선택
            ClickGameplay("StageReview"); // 실제 편성 미리보기
            ClickGameplay("StageEnter"); // 스테이지 입장 확정
            yield return WaitForScene(SceneNames.Gameplay); // 입장 완료 후 스테이지 안내 준비
            AssertGuide("방 이동"); // 첫 방에서 실제 이동 안내 표시
            var hud = Object.FindFirstObjectByType<GameplayUIController>(); // 현재 정상 입장한 실제 Gameplay 화면
            var practiceRoom = hud.Stage.Rooms.GetRoom(hud.Stage.Rooms.Connections[0]); // 검증용 조우의 실제 연결 방
            practiceRoom.roomType = RoomType.Battle; // 재현 가능한 일반 전투 방
            practiceRoom.enemyIds = new List<string> { "EN001", "EN001", "EN001" }; // 여러 조작을 받을 연습 조우 구성
            ClickRoom(hud.Stage, practiceRoom.roomId); // 연결된 화살표를 눌러 첫 전투 진입
            yield return null; // 전투 화면과 안내 갱신
            AssertGuide("공격 대상"); // 이동 후 생존 적을 가리키는 안내
            var strip = GameObject.Find("GameplayEnemyStrip"); // 현재 전투의 공격 대상들
            strip.GetComponentInChildren<Button>().onClick.Invoke(); // 실제 대상 버튼 누르기
            yield return null; // 대상 성공 이후 안내 반영
            AssertGuide("보석 연결"); // 적을 고르면 나타나는 연결 시범
            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 실제 플레이 퍼즐판
            Assert.IsTrue(puzzle.BeginConnection(new BoardPosition(0, 0))); // 보장한 첫 연습 보석 선택
            Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(new BoardPosition(0, 1))); // 보장한 두 번째 연습 보석 연결
            puzzle.EndConnection(false); // 실제 보드 경로 확정
            AssertGuide("보석 연결"); // 낙하 이전에 완료로 넘어가지 않는 안내
            AssertLearned(FirstPlayStep.Connect, false); // 애니메이션 중 디스크 완료 플래그 미기록 확인
            yield return WaitForPracticeRefill(puzzle); // 보석 낙하와 보충까지 확인
            AssertGuide("되돌리기와 취소"); // 첫 보석 경로의 보충까지 마친 뒤 다음 안내
            AssertLearned(FirstPlayStep.Welcome | FirstPlayStep.Planet | FirstPlayStep.Enter | FirstPlayStep.Move | FirstPlayStep.Target | FirstPlayStep.Connect | FirstPlayStep.Physical); // 실제로 완료한 허브·방·공격 조작의 저장 확인
            yield return ResumeFromDisk(); // 실제 저장했던 조우를 이어하기로 다시 실행
            AssertGuide("되돌리기와 취소"); // 완료한 연결 대신 다음 학습 지점 복원
            ClickGameplay("FirstPlaySkip"); // 안내를 건너뛰고 현재 전투 유지
            yield return null; // 숨긴 상태의 화면 갱신
            Assert.IsNull(GameObject.Find("FirstPlayGuide")); // 건너뛴 말풍선 숨김
            Assert.IsTrue(ReadTestSave().firstPlayGuideHidden); // 이어하기에 적용할 건너뛰기 상태 저장
            ClickGameplay("GameplayTutorialOpen"); // 조작 안내 버튼으로 처음 시범 다시 열기
            yield return null; // 재개한 안내의 위치 갱신
            AssertGuide("되돌리기와 취소"); // 건너뛰기 앞의 학습 지점 보존
            Assert.IsFalse(ReadTestSave().firstPlayGuideHidden); // 새 조작 안내에서 다시 저장한 표시 상태
            puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 이어하기에서 교체된 실제 퍼즐판
            var first = new BoardPosition(0, 0); // 취소 연습의 첫 보석
            Assert.IsTrue(puzzle.BeginConnection(first)); // 정상적인 한 칸 선택
            puzzle.EndConnection(false); // 판 안에 한 칸만 놓는 미완성 조작
            AssertLearned(FirstPlayStep.Cancel, false); // 미완성 연결을 명시적 취소로 기록하지 않는지 확인
            var turn = puzzle.TurnNumber; // 정상 취소 전 소비한 턴 수
            StartPracticeRoute(puzzle, GemType.Heal, 2); // 적을 공격하지 않는 짧은 연습 경로
            Assert.AreEqual(ConnectionResult.Backtracked, puzzle.ExtendConnection(first)); // 이전 보석으로 돌아가는 실제 입력
            AssertLearned(FirstPlayStep.Backtrack); // 되돌리기 결과의 디스크 기록
            AssertLearned(FirstPlayStep.Cancel, false); // 돌아가기와 별개인 취소 상태
            puzzle.EndConnection(true); // 보드 밖 놓기로 실제 경로 취소
            AssertLearned(FirstPlayStep.Cancel); // 명시적 취소의 디스크 기록
            Assert.AreEqual(turn, puzzle.TurnNumber); // 취소로 턴이 소비되지 않는지 확인
            yield return null; // 다음 안내 표시를 기다리는 프레임
            AssertGuide("행동력과 턴"); // 취소가 끝난 뒤 턴 안내
            ClickGameplay("GameplayBattlePass"); // 정식 버튼으로 턴을 넘기는 실제 입력
            AssertLearned(FirstPlayStep.Pass); // 유효한 턴 넘기기의 디스크 기록
            ClickGameplay("GameplaySkill1"); // 정식 대표 스킬 사용
            AssertLearned(FirstPlayStep.Skill); // 실제 대표 스킬 실행 성공의 디스크 기록
            StartPracticeRoute(puzzle, GemType.Heal, 4); // 적을 죽이지 않는 네 보석 연결
            puzzle.EndConnection(false); // 첫 콤보의 실제 경로 확정
            yield return WaitForPracticeRefill(puzzle); // 콤보 적용과 실제 보충 완료 대기
            AssertLearned(FirstPlayStep.Combo); // 실제 4연속 콤보 발동 기록
            AssertLearned(FirstPlayStep.Enhanced, false); // 네 보석 때 강화가 생성되지 않는지 확인
            StartPracticeRoute(puzzle, GemType.Heal, 5); // 강화 보석을 만드는 다섯 보석 연결
            puzzle.EndConnection(false); // 강화 보석 생성 경로 확정
            yield return WaitForPracticeRefill(puzzle); // 생성한 강화 보석의 낙하와 보충 대기
            AssertLearned(FirstPlayStep.Enhanced); // 실제 강화 보석 생성 확인
            StartPracticeRoute(puzzle, GemType.Heal, 5); // 기본 행동력 범위에서 남은 피버 게이지 충전
            puzzle.EndConnection(false); // 다음 턴의 피버를 준비하는 확정 입력
            AssertLearned(FirstPlayStep.Fever, false); // 충전만 된 시점에 실제 발동으로 기록되지 않는지 확인
            yield return WaitForPracticeRefill(puzzle); // 새 플레이어 턴의 실제 피버 적용 대기
            AssertLearned(FirstPlayStep.Fever); // 첫 피버 턴이 시작된 상태 저장
            StartPracticeRoute(puzzle, GemType.Heal, 7); // 무지개를 만드는 일곱 보석 연결
            puzzle.EndConnection(false); // 무지개 보석의 실제 생성
            yield return WaitForPracticeRefill(puzzle); // 생성 보석의 보충 완료 대기
            AssertLearned(FirstPlayStep.RainbowCreated); // 피버 행동력으로 무지개를 만든 기록
            Assert.IsTrue(puzzle.BeginConnection(new BoardPosition(0, 6))); // 방금 생성한 무지개 보석 선택
            puzzle.EndConnection(false, allowSingleRainbow: true); // 실제 단독 클릭 기술 실행
            yield return WaitForPracticeRefill(puzzle); // 무지개 클릭 소비 후 실제 보충 대기
            AssertLearned(FirstPlayStep.RainbowClick); // 단독 클릭만 완료로 기록
            AssertLearned(FirstPlayStep.RainbowUltimate, false); // 아직 실행하지 않은 필살기 상태
            StartPracticeRoute(puzzle, GemType.Rainbow, 3); // 생성한 무지개가 세 개 이어진 상황 준비
            puzzle.EndConnection(false); // 무지개 세 개의 실제 필살기 연결
            yield return WaitForPracticeRefill(puzzle); // 필살기 연출과 보충 완료 대기
            AssertLearned(FirstPlayStep.RainbowUltimate); // 필살기 별도 학습 기록
            yield return new ExitPlayMode(); // 실제 씬 통합 검사 종료
        } // 첫 플레이 검사 끝

        private static void AssertLearned(FirstPlayStep expected, bool learned = true) // 실제 파일에 저장한 별도 학습 단계 조회
        { // 디스크 플래그 확인 시작
            Assert.AreEqual(learned, (ReadTestSave().firstPlaySteps & expected) == expected, expected.ToString()); // 예상한 조작 완료 또는 미완료 여부
        } // 디스크 플래그 확인 끝

        private static IEnumerator WaitForPracticeRefill(PuzzleManager puzzle) // 실제 보드 처리와 안내 갱신까지 대기
        { // 보충 확인 시작
            var timeout = Time.realtimeSinceStartup + 10f; // 애니메이션 최대 대기 시간
            while (puzzle.IsResolving && Time.realtimeSinceStartup < timeout) yield return null; // 실제 보석 제거와 낙하 실행
            Assert.IsFalse(puzzle.IsResolving); // 지정 시간 안에 보석 처리 완료 확인
            yield return null; // 저장한 효과를 화면에 반영하는 프레임
        } // 보충 확인 끝

        private static void StartPracticeRoute(PuzzleManager puzzle, GemType type, int length) // 규칙 검증용 보석을 실제 경로로 입력
        { // 조작 가능한 검증 경로 준비 시작
            for (var column = 0; column < length; column++) // 바닥 줄에 필요한 보석 개수 지정
            { // 검증용 보석 설정 시작
                var cell = new BoardPosition(0, column); // 낙하 후에도 위치를 확인할 아래 줄
                puzzle.Board[cell] = type; // 이번 테스트에 사용할 실제 보석 종류
                puzzle.Board.SetSpecial(cell, false); // 일반 보석을 새로 연결하는 조건
                puzzle.Board.SetLockTurns(cell, 0); // 시나리오에서 잠금 영향을 격리한 경로
                if (column == 0) Assert.IsTrue(puzzle.BeginConnection(cell)); // 첫 보석을 실제로 선택
                else Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(cell)); // 다음 인접 칸을 실제 경로에 추가
            } // 검증용 보석 설정 끝
        } // 조작 가능한 검증 경로 준비 끝

        private static void AssertGuide(string title) // 현재 뜬 리아 말풍선의 제목 확인
        { // 말풍선 확인 시작
            var label = GameObject.Find("FirstPlayTitle"); // 실제 게임에 표시한 현재 학습 제목
            Assert.IsNotNull(label, title); // 현재 안내의 표시 여부 확인
            Assert.AreEqual(title, label.GetComponent<TMP_Text>().text); // 성공한 조작과 다음 학습 단계 일치
        } // 말풍선 확인 끝

        [UnityTest] // 행성 선택부터 실제 Gameplay 배경 표시까지 검증
        public IEnumerator MainHub_SelectsEightPlanetsAndEntersTheirStages() // 여덟 행성의 스테이지 목록 및 실제 도전
        { // 행성 선택 검증 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity"); // 실제 데이터 초기화 시작
            yield return new EnterPlayMode(); // 정식 씬 실행
            yield return WaitForScene(SceneNames.Title); // 저장과 게임 데이터 준비
            InitializeIsolatedProfile(); // 사용자 저장과 분리한 새 프로필
            Assert.IsTrue(GameServices.Scenes.Load(SceneNames.MainHub)); // 정식 허브 진입
            yield return WaitForScene(SceneNames.MainHub); // 실제 홈 화면 준비
            Assert.That(GameObject.Find("HubPartyLabel1").GetComponent<TMP_Text>().text, Does.Not.Contain("CHAR_CH")); // 번역 없는 이름 키의 화면 노출 방지
            Assert.IsNotNull(GameObject.Find("HubPartyPortrait1").GetComponent<Image>().sprite); // 홈의 현재 메인 초상화 연결 검증
            var database = GameServices.Data.Database; // 시작한 프로젝트의 실제 카탈로그
            Assert.AreEqual(8, database.Planets.Count); // 선택할 서로 다른 행성 개수
            Assert.AreEqual(25, database.Stages.Count); // 기존 챕터의 실제 목록 보존
            var maps = new HashSet<Sprite>(); // 전체 카탈로그의 전용 스테이지 배경 검증
            ClickGameplay("HubStageSelect"); // 홈에서 행성 선택 화면 열기
            Assert.IsNotNull(GameObject.Find("PlanetGateway")); // 스테이지 이전의 실제 행성 화면
            var backdrop = GameObject.Find("HubPlanetMapBackground"); // 행성 선택에만 보이는 우주 배경
            Assert.IsNotNull(backdrop.GetComponent<Image>().sprite); // 실제 우주 이미지 임포트와 표시 확인
            var route = GameObject.Find("PlanetRoute").GetComponent<RectTransform>(); // 위아래 높이의 기준 항로
            var heights = new HashSet<float>(); // 행성마다 다른 높이인지 확인할 위치 집합
            var previousX = float.NegativeInfinity; // 중앙 항로에서 왼쪽부터 이어지는 가로 위치
            for (var index = 0; index < database.Planets.Count; index++) // 실제 여덟 행성 버튼 배치 확인
            { // 개별 행성 위치 검증 시작
                var position = GameObject.Find($"PlanetChoice{index + 1:00}").GetComponent<RectTransform>().anchoredPosition; // 실제 선택 지점 위치
                Assert.That(position.x, Is.GreaterThan(previousX)); // 항로 왼쪽에서 오른쪽으로 이어지는 행성 순서
                Assert.AreEqual(index % 2 == 0, position.y > route.anchoredPosition.y); // 항로 위아래의 교차 위치
                Assert.IsTrue(heights.Add(position.y)); // 모든 행성의 고유 높이
                previousX = position.x; // 다음 행성과 비교할 가로 위치
            } // 개별 행성 위치 검증 끝
            for (var index = 0; index < database.Planets.Count; index++) // 모든 행성의 선택 동선과 데이터 확인
            { // 개별 행성 검증 시작
                var planet = database.Planets[index]; // 선택한 행성의 UI 순서와 등록값
                Assert.IsNotNull(planet.Portrait); // 개별 행성 이미지 연결 확인
                Assert.AreEqual(10, planet.Stages.Count); // 각 행성에 연결된 플레이 개수
                foreach (var stage in planet.Stages) // 행성의 실제 맵을 만들 수 있는지 확인
                { // 개별 스테이지 진입 가능 검증 시작
                    Assert.IsNotNull(stage.BattleBackground); // 전투 화면에 할당할 배경 스프라이트 확인
                    Assert.IsTrue(maps.Add(stage.BattleBackground)); // 서로 다른 전투 배경 80장의 연결
                    Assert.IsTrue(StageEntry.TryCreate(database, GameServices.Save.Data, stage.Id, out _, out var feedback), feedback); // 새 저장에서도 실제 맵 생성 가능
                } // 개별 스테이지 진입 가능 검증 끝
                ClickGameplay($"PlanetChoice{index + 1:00}"); // 해당 행성 클릭으로 스테이지 목록 이동
                Assert.IsFalse(backdrop.activeSelf); // 스테이지 목록에서 우주선 내부 배경 복원
                Assert.AreEqual(10, GameObject.Find("StageChoiceList").GetComponentsInChildren<Button>().Length); // 행성 선택 후 보이는 실제 스테이지 버튼
                if (index + 1 < database.Planets.Count) ClickGameplay("PlanetBack"); // 다른 행성을 확인할 수 있는 복귀
            } // 개별 행성 검증 끝

            var expected = database.Planets[7].Stages[9]; // 마지막 행성의 마지막 스테이지 원본
            GameObject.Find("StageListViewport").GetComponent<ScrollRect>().verticalNormalizedPosition = 0f; // 화면에서 열 번째 스테이지까지 스크롤
            Canvas.ForceUpdateCanvases(); // 바뀐 스크롤 영역을 실제 화면과 동기화
            ClickGameplay("StageChoice10"); // 실제 열 번째 스테이지 선택
            ClickGameplay("StageReview"); // 확정 편성과 선택한 행성 확인
            ClickGameplay("StageEnter"); // 저장을 거쳐 실제 플레이 시작
            yield return WaitForScene(SceneNames.Gameplay); // 전투와 탐험을 사용하는 실제 씬 준비
            var gameplay = Object.FindFirstObjectByType<GameplayUIController>(); // 스테이지 세션 수신 확인
            Assert.AreEqual(expected.Id, gameplay.Stage.Session.stageId); // 선택한 행성과 스테이지의 실제 입장
            Assert.AreSame(expected.BattleBackground, GameObject.Find("BattleBackground").GetComponent<Image>().sprite); // 행성 테마의 실제 화면 표시
            yield return new ExitPlayMode(); // 테스트 프로필과 씬 종료
        } // 행성 선택 검증 끝

        private static int MapVertexCount(GameplayMinimapView minimap) // 실제 방문 지도에 그려지는 도형 검증
        { // 미니맵 정점 검사 시작
            using var mesh = new VertexHelper(); // 배치 모드에서도 캔버스 입력을 읽을 렌더링 버퍼
            var draw = typeof(GameplayMinimapView).GetMethod("OnPopulateMesh", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null); // 정점 버퍼를 받는 지도 생성 메서드
            draw.Invoke(minimap, new object[] { mesh }); // 현재 방문 정보로 그린 지도의 정점 채우기
            return mesh.currentVertCount; // 사각형 하나당 정점 네 개의 합계
        } // 미니맵 정점 검사 끝

        private static void InitializeIsolatedProfile() // 모든 실제 버튼 저장을 테스트 전용 폴더로 연결
        { // 테스트 프로필 생성 시작
            var directory = Path.Combine(Path.GetTempPath(), $"project-p-gameplay-{System.Guid.NewGuid():N}"); // 이번 실행의 격리된 저장 위치
            SessionState.SetString(SaveDirectoryKey, directory); // 플레이 도메인 이후에도 확인할 위치
            GameServices.Save.Initialize(GameServices.Data.Database, directory); // 실제 사용자 저장에서 테스트 프로필로 변경
            GameServices.Save.CreateNewSave(); // 정상 새 게임 형식으로 파일 준비
        } // 테스트 프로필 생성 끝

        private static SaveData ReadTestSave() => JsonUtility.FromJson<SaveData>(File.ReadAllText(Path.Combine(SessionState.GetString(SaveDirectoryKey, ""), "save.json"))); // 격리한 프로필의 실제 메인 저장 읽기

        private static IEnumerator ResumeFromDisk() // 타이틀에서 이어하기를 눌러 Gameplay까지 실제 이동
        { // 디스크 상태로 재개 시작
            Assert.IsTrue(GameServices.Scenes.Load(SceneNames.Title)); // 스테이지 씬에서 나와 타이틀 열기
            yield return WaitForScene(SceneNames.Title); // 타이틀 입력 초기화 대기
            GameServices.Save.Initialize(GameServices.Data.Database, SessionState.GetString(SaveDirectoryKey, "")); // 기존 게임 메모리 대신 저장 파일에서 다시 읽기
            var titleContinue = GameObject.Find("ContinueButton").GetComponent<Button>(); // 실제 타이틀 이어하기 버튼
            Assert.IsTrue(titleContinue.interactable); // 유효한 저장에서 이어하기 허용
            titleContinue.onClick.Invoke(); // 타이틀의 저장 이어하기 입력
            yield return WaitForScene(SceneNames.MainHub); // 저장을 불러온 MainHub 대기
            var resume = GameObject.Find("HubContinue").GetComponent<Button>(); // 허브의 중단 도전 이어하기
            Assert.IsTrue(resume.interactable); // 실제 저장한 스테이지의 재개 가능 여부
            resume.onClick.Invoke(); // 해당 스테이지에 복원으로 진입
            yield return WaitForScene(SceneNames.Gameplay); // 저장한 Gameplay의 HUD와 세션 복원
        } // 디스크 상태로 재개 끝

        private static IEnumerator WaitForScene(string scene) // 비동기 전환과 화면 조작 준비 대기
        { // 씬 전환 대기 시작
            var deadline = Time.realtimeSinceStartup + 20f; // 무한 대기를 방지하는 씬 전환 범위
            while ((!GameServices.IsReady || GameServices.Scenes.IsLoading || SceneManager.GetActiveScene().name != scene) && Time.realtimeSinceStartup < deadline) yield return null; // 실제 장면 도달까지 기다림
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name); // 올바른 게임 화면 도착 확인
            yield return null; // Start에서 실제 버튼을 연결할 다음 프레임
        } // 씬 전환 대기 끝

        private static void EnterStageFromCatalog() // 허브의 정식 접근 경로에서 재도전 검증
        { // 정식 스테이지 입장 검사 시작
            GameObject.Find("HubStageSelect").GetComponent<Button>().onClick.Invoke(); // 홈의 정식 스테이지 선택 버튼
            ClickGameplay("PlanetCampaign"); // 이전 챕터 스테이지를 재현하는 기존 캠페인 선택
            var stage = GameObject.Find("StageChoice01"); // 현재 챕터의 등록된 스테이지 선택지
            Assert.IsNotNull(stage, "정식 스테이지 선택 목록"); // 허브에 실제 카탈로그 표시
            stage.GetComponent<Button>().onClick.Invoke(); // 이미 클리어한 스테이지 선택
            Assert.That(GameObject.Find("StageDetails").GetComponent<TMP_Text>().text, Does.Contain("권장 Lv. 1")); // 실제 원본의 권장 레벨
            var reward = GameObject.Find("StageRewardDetails").GetComponent<TMP_Text>().text; // 스테이지 보상표 미리보기
            Assert.That(reward, Does.Contain("EXP 200")); // 실제 스테이지 정산용 경험치
            Assert.That(reward, Does.Contain("최초 보상 수령 완료")); // 이미 받았던 최초 보상 표시
            GameObject.Find("StageReview").GetComponent<Button>().onClick.Invoke(); // 새 도전의 확정 편성 검토
            Assert.That(GameObject.Find("StagePartyReview").GetComponent<TMP_Text>().text, Does.Contain("CH006")); // 허브에서 확정한 실제 파티
            Assert.IsFalse(GameServices.Game.HasPendingSession); // 최종 입장 전에는 새 세션 없음
            var entry = GameObject.Find("StageEnter").GetComponent<Button>(); // 정식 스테이지 입장 확정
            Assert.IsTrue(entry.interactable); // 이미 클리어한 스테이지 재도전 허용
            entry.onClick.Invoke(); // 새 스테이지와 맵 생성 후 Gameplay 진입
            Assert.IsTrue(GameServices.Game.HasPendingSession); // 선택 스테이지의 실제 세션 전달
        } // 정식 스테이지 입장 검사 끝

        private static void WaitThroughEnemyTurns(StageManager stage) // 실제 턴 넘기기 버튼으로 패배까지 진행
        { // 적 공격을 받는 턴 진행 시작
            var pass = GameObject.Find("GameplayBattlePass").GetComponent<Button>(); // 실제 전투의 턴 넘기기 버튼
            for (var i = 0; i < 12 && stage.State == GameplayStateType.Battle; i++) // 첫 방의 공격으로 패배를 재현할 만큼 진행
            { // 적이 준비될 다음 행동 요청 시작
                Assert.IsTrue(pass.interactable); // 적 단계가 자동 처리되어 다시 넘길 수 있는 상태
                pass.onClick.Invoke(); // 플레이어 턴 종료 후 실제 적 행동
            } // 적이 준비될 다음 행동 요청 끝
        } // 적 공격을 받는 턴 진행 끝

        private static void FinishWithRealGemPath(PuzzleManager puzzle) // 실제 보석 경로로 승리와 뒤에 남은 회복 테스트
        { // 결정적인 보석 효과 준비 시작
            var first = new BoardPosition(0, 0); // 첫 번째 적을 쓰러뜨릴 보석
            var second = new BoardPosition(0, 1); // 생존한 두 번째 적에게 적용할 보석
            var third = new BoardPosition(0, 2); // 전투 승리 직전 메인 체력 회복
            puzzle.Stats = new CombatStats(4000, 4000, puzzle.Stats.MaxHealth); // 실제 보석 판정에서 적 최대 체력보다 충분한 검증 스탯
            puzzle.Board[first] = GemType.Physical; // 경로의 첫 물리 공격
            puzzle.Board[second] = GemType.Magic; // 선택된 생존 대상 후속 공격
            puzzle.Board[third] = GemType.Heal; // 공격 대상이 없어도 적용할 회복
            Assert.IsTrue(puzzle.BeginConnection(first)); // 실제 보드에서 경로 입력 시작
            Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(second)); // 두 번째 공격 연결
            Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(third)); // 남은 회복 연결
            puzzle.EndConnection(false); // 보드 안에 경로를 확정하고 낙하 시작
        } // 결정적인 보석 효과 준비 끝

        private static void MoveThroughHudToBattle(StageManager stage, int goal = -1) // 최초 전투 또는 지정된 보스 방을 실제 버튼으로 선택
        { // 실제 전투 경로 찾기 시작
            var queue = new Queue<int>(); // 연결로 방문할 방 후보
            var from = new Dictionary<int, int> { [0] = -1 }; // 입구와 경로의 이전 방 추적
            queue.Enqueue(0); // 입구에서 탐색 시작
            var battle = -1; // 아직 발견하지 않은 전투 방
            while (queue.Count > 0 && battle < 0) // 전투를 찾기 전 연결된 방 탐색
            { // 현재 방의 연결 검사 시작
                var id = queue.Dequeue(); // 이번에 확인할 방
                var room = stage.Rooms.GetRoom(id); // 실제 지도에 있는 방
                if (goal < 0 ? room.IsBattle : id == goal) battle = id; // 첫 전투 또는 지정 목표 방 선택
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
                var intermediate = stage.Rooms.GetRoom(destination); // 검증 경로에 무작위로 배치된 방
                if (intermediate.VisibleType is RoomType.Story or RoomType.Recovery || (goal < 0 && intermediate.VisibleType == RoomType.Event)) intermediate.roomType = RoomType.Empty; // 전투 전용 검사에서 불필요한 상호작용 제외
                if (goal >= 0 && destination != goal && intermediate.IsBattle) intermediate.roomType = RoomType.Empty; // 지정 보스 검증에서 중간 전투 생략
                ClickRoom(stage, destination); // 씬의 실제 방향 입력 사용
                Assert.AreEqual(destination, stage.Session.currentRoomIndex); // 선택한 방으로 들어갔는지 확인
                if (stage.State == GameplayStateType.Shop) GameObject.Find("GameplayShopLeave").GetComponent<Button>().onClick.Invoke(); // 실제 경로의 상점을 나가고 이동 계속
                if (stage.State == GameplayStateType.Event) ClickGameplay("GameplayEventChoice2"); // 보스 앞 사건의 실제 선택을 확정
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

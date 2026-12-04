using System.Collections; // Unity 씬 및 플레이 모드 테스트
using System.Collections.Generic; // 실제 맵에서 전투까지의 이동 기록
using System.IO; // 격리된 테스트 저장 파일 확인
using System.Reflection; // 실제 사용자 저장 경로를 피해 검증 파일 연결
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
            var defaults = new SaveData(); // 실제 디스크에 저장하지 않는 테스트용 시작 진행 데이터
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
            GameObject.Find("GameplayMove1").GetComponent<Button>().onClick.Invoke(); // 보상 확인 후 다음 방으로 실제 이동
            Assert.AreEqual(next, session.currentRoomIndex); // 선택한 연결 방으로 이동 완료
            yield return new ExitPlayMode(); // 실제 씬 검증 종료
        } // Gameplay 씬 검사 끝

        private static void VerifyMainHubPanels() // 메인 허브의 실제 내비게이션과 진행 표시
        { // 허브의 홈 상태 확인 시작
            var home = GameObject.Find("HubHomePanel"); // 초기 홈 패널
            Assert.IsNotNull(home, "정식 MainHub 홈 패널"); // 타이틀 진입과 같은 기본 상태
            Assert.IsNull(GameObject.Find("SettingsPanel"), "허브 첫 화면에 설정 창이 열리면 안 됩니다."); // 기본 상태에서 탐색 버튼 입력 차단 방지
            Assert.That(GameObject.Find("HubGrowthCurrency").GetComponent<TMP_Text>().text, Does.Contain("125")); // 저장된 공용 성장 재화 표시
            Assert.That(GameObject.Find("HubStageProgress").GetComponent<TMP_Text>().text, Does.Contain("1 / 1")); // 실제 스테이지 완료 수 표시
            Assert.That(GameObject.Find("HubRosterProgress").GetComponent<TMP_Text>().text, Does.Contain("16")); // 실제 시작 보유 캐릭터 수 표시
            Assert.IsFalse(GameObject.Find("HubContinue").GetComponent<Button>().interactable); // 중단 세션이 없을 때 이어하기 잠금
            var sceneHandle = SceneManager.GetActiveScene().handle; // 패널 전환 전 허브 씬 인스턴스
            GameObject.Find("HubNavCharacters").GetComponent<Button>().onClick.Invoke(); // 실제 캐릭터 메뉴 클릭
            Assert.IsTrue(GameObject.Find("HubCharactersPanel") != null); // 같은 허브의 캐릭터 내비게이션 표시
            VerifyCharacterProfile(); // 실제 목록과 선택한 캐릭터의 상세 정보 검증
            Assert.IsFalse(home.activeSelf); // 홈 패널과 겹치지 않게 비활성
            GameObject.Find("HubNavGrowth").GetComponent<Button>().onClick.Invoke(); // 성장 메뉴 클릭
            Assert.IsTrue(GameObject.Find("HubGrowthPanel") != null); // 성장 패널 표시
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
            SavePartyIntoTestFile(confirm); // 실제 버튼의 디스크 저장과 데이터 반영 검증
            Assert.IsFalse(confirm.interactable); // 확정 후 동일 편성 중복 저장 잠금
            Assert.That(GameObject.Find("PartyPassive").GetComponent<TMP_Text>().text, Does.Contain(GameServices.Data.Database.GetCharacter("CH006").Passive.Id)); // 패시브 자리의 실제 발동 효과 표시
        } // 편성 조작 검사 끝

        private static void SavePartyIntoTestFile(Button confirm) // 실제 UI의 확정 저장을 격리된 파일로 검증
        { // 테스트 저장 연결 시작
            var save = GameServices.Save; // 현재 씬에서 사용하는 저장 서비스
            var pathField = typeof(SaveManager).GetField("savePath", BindingFlags.Instance | BindingFlags.NonPublic); // 테스트 파일로 바꿀 진행 저장 경로
            Assert.IsNotNull(pathField, "확정 편성 검증용 저장 경로"); // 실제 개인 저장을 건드리기 전 격리 경로 확인
            var originalPath = pathField.GetValue(save); // 테스트 이후 복구할 원래 위치
            var path = Path.Combine(Path.GetTempPath(), $"project-p-day26-{System.Guid.NewGuid():N}.json"); // 이번 테스트 전용 임시 파일
            try // 검사 결과와 관계없이 저장 환경 복구
            { // 테스트 파일에 편성 저장 시작
                pathField.SetValue(save, path); // 실제 게임 저장 대신 임시 경로 전달
                confirm.onClick.Invoke(); // 사용자가 고른 네 자리를 실제 버튼으로 저장
                var written = JsonUtility.FromJson<SaveData>(File.ReadAllText(path)); // 저장한 JSON을 같은 포맷으로 읽기
                CollectionAssert.AreEqual(new[] { "CH001", "CH006", "CH009", "CH013" }, written.hubPartyIds); // 디스크에 기록한 네 자리와 순서 확인
            } // 테스트 파일에 편성 저장 끝
            finally // 실제 저장 경로와 테스트 파일 복구
            { // 테스트 임시 상태 정리 시작
                pathField.SetValue(save, originalPath); // 원래 저장 경로로 복구
                File.Delete(path); // 이번 테스트가 만든 파일만 삭제
                File.Delete(path + ".tmp"); // 실패 시 남을 수 있는 임시 교체 파일 삭제
            } // 테스트 임시 상태 정리 끝
        } // 테스트 저장 연결 끝

        private static void EnterStageFromCatalog() // 허브의 정식 접근 경로에서 재도전 검증
        { // 정식 스테이지 입장 검사 시작
            GameObject.Find("HubStageSelect").GetComponent<Button>().onClick.Invoke(); // 홈의 정식 스테이지 선택 버튼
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

using System.Collections; // 플레이 모드 대기
using System.Linq; // 적 뷰와 행동 목록 검사
using NUnit.Framework; // 데이터와 화면 검증
using ProjectP.Core; // Boot를 거친 씬 이름 확인
using ProjectP.Data; // 적 정의 조회
using ProjectP.Dev; // 개발 전투 버튼 명령
using ProjectP.Gameplay.Battle; // 적 HUD 참조
using ProjectP.Gameplay.Puzzle; // 개발 전투의 실제 보석 보드
using TMPro; // 실제 HUD 문구 읽기
using UnityEditor; // Unity 에셋 로드
using UnityEditor.SceneManagement; // 개발 씬 열기
using UnityEngine; // 화면 오브젝트와 좌표
using UnityEngine.SceneManagement; // 현재 씬 확인
using UnityEngine.TestTools; // 에디터 플레이 모드 전환
using UnityEngine.UI; // 실제 미리보기 버튼과 아이콘

namespace ProjectP.Tests.EditMode // 적 에셋과 개발 씬 검증
{ // 테스트 영역 시작
    public class EnemyBattleSceneTests // 12일차 적 프로토타입 검증
    { // 통합 검증 시작
        [UnityTest] // 실제 데이터베이스 에셋 사용
        public IEnumerator EnemyCatalog_RegistersThreeDistinctPatternsAndBoardParameters() // 레퍼런스와 기획서 수치 검사
        { // 적 에셋 검증 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset"); // Boot 데이터베이스 읽기
            var enemies = database.Enemies.Where(enemy => enemy.Rank == EnemyRank.Normal).ToArray(); // 등록된 일반 적 3종
            Assert.AreEqual(3, enemies.Length); // 프로토타입 적 수 확인
            CollectionAssert.AreEqual(new[] { 500, 400, 450 }, enemies.Select(enemy => enemy.BaseStats.MaxHp)); // 기획서의 기본 체력
            CollectionAssert.AreEqual(new[] { 2, 3, 2 }, enemies.Select(enemy => enemy.BaseActionCount)); // 기획서의 기본 행동 카운트
            CollectionAssert.AreEqual(new[] { EnemyRole.Attacker, EnemyRole.Mage, EnemyRole.BoardDisruptor }, enemies.Select(enemy => enemy.Role)); // 적 유형 순서
            CollectionAssert.AreEqual(new[] { "ENEMY_SKILL_EN001_01", "ENEMY_SKILL_EN001_01", "ENEMY_SKILL_EN001_02" }, enemies[0].ActionPattern.Select(action => action.Id)); // 공격형 행동 순서
            CollectionAssert.AreEqual(new[] { EnemyActionKind.Damage, EnemyActionKind.Status, EnemyActionKind.Damage }, enemies[1].ActionPattern.Select(action => action.Kind)); // 마법형 행동 순서
            CollectionAssert.AreEqual(new[] { EnemyActionKind.Damage, EnemyActionKind.Board, EnemyActionKind.Damage }, enemies[2].ActionPattern.Select(action => action.Kind)); // 방해형 행동 순서
            Assert.AreNotEqual(enemies[0].ActionPattern[0].PowerMultiplier, enemies[0].ActionPattern[2].PowerMultiplier); // 강공격의 개별 배율
            var status = enemies[1].ActionPattern[1]; // 마법형 디버프 정의
            Assert.AreEqual((EnemyStatusKind.DamageOverTime, 12, 3), (status.StatusKind, status.StatusAmount, status.DurationTurns)); // 개별 상태 수치
            var board = enemies[2].ActionPattern[1]; // 보드 방해 정의
            Assert.AreEqual((EnemyActionTarget.PuzzleBoard, EnemyBoardEffect.Lock, EnemyBoardTarget.RandomNormalGem, 2, 1), // 방해 사양에서 읽을 대상·개수·시간
                (board.Target, board.BoardEffect, board.BoardTarget, board.BoardCellCount, board.DurationTurns)); // 에셋에 지정한 개별 설정
            Assert.IsTrue(enemies.All(enemy => enemy.Portrait != null && enemy.ActionPattern.All(action => action.Icon != null))); // 초상과 행동 아이콘 참조
            yield break; // 에셋 검증 종료
        } // 적 에셋 검증 끝

        [UnityTest] // 실제 개발 전투 씬 실행
        public IEnumerator DevBattle_ShowsHealthCountdownAndUpcomingActionsUpToFiveEnemies() // 화면 위젯과 예고 조작 확인
        { // 플레이 검증 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Dev/Dev_BattleTest.unity"); // 개발 전투 씬 열기
            yield return new EnterPlayMode(); // 실제 Boot와 화면 초기화
            var deadline = Time.realtimeSinceStartup + 15f; // 대기 시간 제한
            while ((SceneManager.GetActiveScene().name != SceneNames.DevBattleTest || VisibleCards().Length == 0) && Time.realtimeSinceStartup < deadline) yield return null; // Boot 복귀와 HUD 표시 대기
            var cards = VisibleCards(); // 현재 배치된 적 카드
            Assert.AreEqual(3, cards.Length); // 기본 미리보기 적 수
            Assert.AreEqual("HP 500 / 500", Label(cards[0], "HpLabel")); // 공격형 체력 숫자
            Assert.AreEqual("행동까지 2턴", Label(cards[2], "CountLabel")); // 방해형 기본 카운트
            Assert.AreEqual("약공격", Label(cards[2], "ActionLabel")); // 방해형의 첫 행동
            Assert.AreEqual("대상 · 메인 캐릭터", Label(cards[0], "TargetLabel")); // 공격 대상 표시
            Assert.That(Label(cards[0], "DetailLabel"), Does.Contain("예상 피해")); // 일반 공격 피해 예고
            Assert.IsNotNull(cards[0].transform.Find("ActionIcon").GetComponent<Image>().sprite); // 다음 행동의 실제 아이콘 이미지

            var preview = GameObject.Find("PreviewAdvance").GetComponent<Button>(); // 미리보기 진행 버튼
            preview.onClick.Invoke(); // 행동 카운트 한 번 감소
            Assert.AreEqual("행동까지 1턴", Label(cards[2], "CountLabel")); // 감소한 행동 카운트
            Assert.AreEqual(0.5f, cards[2].transform.Find("ActionBar/Fill").GetComponent<RectTransform>().anchorMax.x, 0.01f); // 반까지 차오른 행동 게이지
            preview.onClick.Invoke(); // 행동 준비 상태 도달
            Assert.AreEqual("행동 가능 · 0턴", Label(cards[2], "CountLabel")); // 0턴 행동 가능 표시
            preview.onClick.Invoke(); // 행동 대신 다음 예고로 이동
            Assert.AreEqual("보드 방해", Label(cards[2], "ActionLabel")); // 패턴에 따른 다음 예고
            Assert.AreEqual("대상 · 퍼즐 보드", Label(cards[2], "TargetLabel")); // 방해의 실제 대상
            Assert.That(Label(cards[2], "DetailLabel"), Does.Contain("2칸 잠금 · 1턴")); // 방해 방식과 수치 예고
            Assert.AreEqual("HP 500 / 500", Label(cards[0], "HpLabel")); // 미리보기 조작 중 HP 유지
            preview.onClick.Invoke(); // 남은 마법형 카운트를 0으로 감소
            preview.onClick.Invoke(); // 마법형의 다음 행동 예고 확인
            Assert.AreEqual("디버프", Label(cards[1], "ActionLabel")); // 마법형의 고정 패턴 두 번째 행동
            Assert.AreEqual("지속 피해 12 / 턴 · 3턴", Label(cards[1], "DetailLabel")); // 상태 효과의 수치와 지속 시간 표시

            GameObject.Find("PreviewFive").GetComponent<Button>().onClick.Invoke(); // 최대 5명 배치 미리보기
            Canvas.ForceUpdateCanvases(); // 새로운 가로 배치 갱신
            cards = VisibleCards(); // 활성 카드 재조회
            Assert.AreEqual(5, cards.Length); // 최대 5명 UI 배치 확인
            Assert.IsTrue(cards.Zip(cards.Skip(1), (left, right) => left.transform.localPosition.x < right.transform.localPosition.x).All(next => next)); // 카드의 왼쪽부터 순서 확인
            Assert.AreEqual("일반 공격", Label(cards[0], "ActionLabel")); // 새 배치에서 첫 행동으로 복구
            yield return new ExitPlayMode(); // 에디터 모드 복귀
        } // 플레이 검증 끝

        [UnityTest] // 실제 전투 모드 보석 경로 통합 검증
        public IEnumerator DevBattle_SelectsATargetAndRetargetsBeforeBoardRefillCompletes() // 대상 선택과 처리 순서 검증
        { // 전투 턴 검증 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Dev/Dev_BattleTest.unity"); // 실제 개발 전투 씬 열기
            yield return new EnterPlayMode(); // Boot와 개발 씬 초기화
            var deadline = Time.realtimeSinceStartup + 15f; // 개발 씬 시작 대기 제한
            while ((SceneManager.GetActiveScene().name != SceneNames.DevBattleTest || !GameServices.IsReady || GameObject.Find("BattleMode") == null) && Time.realtimeSinceStartup < deadline) yield return null; // 전투 씬 조립과 시작 버튼 대기
            yield return null; // 초기 보드와 적 카드의 한 프레임 표시 보장
            var cards = VisibleCards(); // 화면 왼쪽부터 적 카드
            Assert.AreEqual(3, cards.Length); // 활성 전투 카드 수 확인
            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 개발 씬의 실제 퍼즐 상태
            Assert.IsNotNull(puzzle, "전투 씬의 BattlePuzzle 누락"); // 실제 퍼즐 컴포넌트 확인
            while (puzzle.Board == null && Time.realtimeSinceStartup < deadline) yield return null; // 실제 보석 보드가 준비될 때까지 대기
            Assert.IsNotNull(puzzle.Board, "전투 퍼즐 보드 미초기화"); // 기본 보드 준비 확인
            var battleMode = GameObject.Find("BattleMode")?.GetComponent<Button>(); // 실제 전투 모드 전환 버튼
            Assert.IsNotNull(battleMode, "전투 모드 전환 버튼 누락"); // 전투 시작 버튼 확인
            Assert.IsFalse(puzzle.CanAct); // 단독 예고 중 퍼즐 입력 잠금
            battleMode.onClick.Invoke(); // 실제 전투 턴 시작
            Assert.IsTrue(puzzle.CanAct); // 첫 플레이어 턴 이후 보석 입력 가능
            Assert.AreEqual(1, puzzle.TurnNumber); // 첫 보드 턴 확인
            var health = GameObject.Find("TargetStats").GetComponent<TMP_Text>(); // 실제 메인 체력 표시
            var entryHealth = health.text; // 진입 체력과 시작 보호막 문구
            cards[1].GetComponent<Button>().onClick.Invoke(); // HP 400 마법형을 직접 현재 대상으로 선택
            var accent = (Color)new Color32(242, 193, 78, 255); // 선택 테두리 색
            Assert.AreEqual(accent, cards[1].transform.Find("Border").GetComponent<Image>().color); // 선택한 마법형 강조

            var first = new BoardPosition(0, 0); // 첫 공격 보석 위치
            var second = new BoardPosition(0, 1); // 다음 공격 보석 위치
            puzzle.Stats = new CombatStats(2000, 40, 1040); // 첫 공격만 처치할 수 있는 재현 스탯
            puzzle.Board[first] = GemType.Physical; // 선택 대상 처치에 사용할 물리 보석
            puzzle.Board[second] = GemType.Magic; // 다음 생존 대상에 적용할 마법 보석
            Assert.IsTrue(puzzle.BeginConnection(first)); // 실제 보드 경로 시작
            Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(second)); // 두 번째 보석 연결
            puzzle.EndConnection(false); // 보드 안에서 실제 보석 경로 확정
            Assert.IsTrue(puzzle.IsResolving); // 보석 제거와 낙하 연출 중
            Assert.AreEqual("HP 0 / 400", Label(cards[1], "HpLabel")); // 고른 적이 즉시 쓰러짐
            Assert.AreEqual("행동까지 2턴", Label(cards[0], "CountLabel")); // 보드 완료 전 생존 적 카운트 유지
            var firstSelected = cards[0].transform.Find("Border").GetComponent<Image>().color == accent; // 왼쪽 생존 적 선택 여부
            var lastSelected = cards[2].transform.Find("Border").GetComponent<Image>().color == accent; // 오른쪽 생존 적 선택 여부
            Assert.AreNotEqual(firstSelected, lastSelected); // 살아 있는 적 정확히 한 마리 선택
            var selected = firstSelected ? 0 : 2; // 자동 지정된 생존 적 순번
            Assert.AreEqual(selected == 0 ? "HP 491 / 500" : "HP 442 / 450", Label(cards[selected], "HpLabel")); // 초과 피해 없이 저항을 거친 후속 피해만 적용

            deadline = Time.realtimeSinceStartup + 10f; // 보석 낙하·보충 대기 제한
            while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) yield return null; // 실제 보충이 끝나는 프레임까지 대기
            Assert.IsFalse(puzzle.IsResolving); // 실제 보드 보충 완료
            Assert.AreEqual("행동까지 1턴", Label(cards[0], "CountLabel")); // 완료 이후 살아 있는 적의 카운트 한 번 차감
            Assert.IsFalse(puzzle.CanAct); // 적 단계 중 플레이어 보드 입력 잠금
            GameObject.Find("PreviewAdvance").GetComponent<Button>().onClick.Invoke(); // 적 단계 완료와 다음 플레이어 턴
            Assert.AreEqual(2, puzzle.TurnNumber); // 새로운 플레이어 턴 확인
            Assert.IsTrue(puzzle.CanAct); // 시작 순서 처리 후 보드 입력 재개

            var skill = GameObject.Find("PartySkill1").GetComponent<Button>(); // 메인의 실제 대표 스킬 버튼
            var supportSkill = GameObject.Find("PartySkill2").GetComponent<Button>(); // 다른 파티 대표 스킬 버튼
            var skillText = skill.GetComponentInChildren<TMP_Text>(); // 실제 버튼의 쿨타임 글자
            var targetHp = Label(cards[selected], "HpLabel"); // 스킬 사용 전 공격 대상 체력
            Assert.IsTrue(puzzle.BeginConnection(first)); // 플레이어가 보석 연결을 그리기 시작
            Assert.IsFalse(skill.interactable); // 드래그 중에는 대표 스킬 버튼 잠김
            skill.onClick.Invoke(); // 프로그램 호출에서도 전투 규칙으로 차단
            Assert.AreEqual(targetHp, Label(cards[selected], "HpLabel")); // 드래그에 스킬 피해 미발생
            puzzle.CancelConnection(); // 보석 경로 취소로 스킬 사용 가능
            Assert.IsTrue(skill.interactable); // 연결을 취소하면 스킬 버튼 복구
            skill.onClick.Invoke(); // 메인 스킬로 선택 적 공격
            Assert.AreNotEqual(targetHp, Label(cards[selected], "HpLabel")); // 실제 적 HP에 스킬 피해 반영
            Assert.That(skillText.text, Does.Contain("3턴")); // 스킬 원본의 쿨타임 화면 반영
            Assert.IsFalse(supportSkill.interactable); // 같은 턴의 다른 대표 스킬도 잠금
            Assert.IsTrue(puzzle.CanAct); // 스킬 사용 뒤 보석 입력은 가능
            var advance = GameObject.Find("PreviewAdvance").GetComponent<Button>(); // 실제 전투 턴 조작 버튼
            advance.onClick.Invoke(); // 보석 없이 턴 넘기기
            advance.onClick.Invoke(); // 다음 플레이어 턴 시작
            Assert.That(skillText.text, Does.Contain("2턴")); // 다음 턴의 쿨타임 1 차감
            Assert.IsTrue(supportSkill.interactable); // 새 턴에서 다른 대표 스킬 사용 가능
            Assert.AreNotEqual(entryHealth, health.text); // 행동 카운트가 0인 적들의 실제 피해 처리

            for (var turn = 3; turn <= 4; turn++) // 방해형의 두 번째 행동이 준비되는 턴까지
            { // 예정된 적 행동 진행 시작
                advance.onClick.Invoke(); // 보석을 쓰지 않고 플레이어 행동 종료
                advance.onClick.Invoke(); // 적의 실제 스킬 처리
            } // 예정된 적 행동 진행 끝

            var locked = LockedGems(puzzle.Board); // 방해형 스킬로 잠긴 실제 칸
            Assert.AreEqual(2, locked.Length); // 보드 에셋의 잠금 개수 확인
            Assert.IsFalse(puzzle.BeginConnection(locked[0])); // 다음 플레이어 턴의 잠금 입력 차단
            var lockMark = GameObject.Find($"Cell {locked[0].Row},{locked[0].Column}").transform.Find("GemLock"); // 잠긴 칸의 화면 표시
            Assert.IsTrue(lockMark.gameObject.activeSelf); // 실제로 보이는 잠금 표시
            advance.onClick.Invoke(); // 보석 잠금 상태에서 턴 넘기기
            Assert.AreEqual(0, LockedGems(puzzle.Board).Length); // 한 플레이어 턴 종료 후 잠금 만료
            Assert.IsFalse(lockMark.gameObject.activeSelf); // 만료 후 잠금 화면 표시 제거
            advance.onClick.Invoke(); // 적 행동 후 다음 플레이어 턴

            for (var turn = 0; turn < 80 && advance.interactable; turn++) // 메인의 체력이 소진될 때까지 일정한 턴 넘기기
            { // 실제 전투 패배 재현 시작
                advance.onClick.Invoke(); // 플레이어 턴 넘기기
                advance.onClick.Invoke(); // 행동 가능한 적들의 실제 공격
            } // 실제 전투 패배 재현 끝

            var retry = GameObject.Find("PreviewReset").GetComponent<Button>(); // 같은 방에서 다시 시도할 버튼
            Assert.AreEqual("재도전", retry.GetComponentInChildren<TMP_Text>().text); // 패배 후 표시되는 재도전 문구
            Assert.That(health.text, Does.Contain("HP 0 /")); // 메인 체력 0으로 종료한 전투
            Assert.IsFalse(puzzle.CanAct); // 패배한 전투의 보드 입력 차단
            var previousBoard = puzzle.Board; // 패배한 시도의 보드 인스턴스
            var previousSeed = puzzle.Seed; // 패배한 보드의 시드
            retry.onClick.Invoke(); // 실제 같은 방 재도전 버튼
            Assert.AreNotSame(previousBoard, puzzle.Board); // 재도전용 새 보드 생성
            Assert.AreNotEqual(previousSeed, puzzle.Seed); // 이전과 다른 보드 시드
            Assert.AreEqual(entryHealth, health.text); // 방 진입 당시의 체력 복구
            Assert.AreEqual("HP 400 / 400", Label(cards[1], "HpLabel")); // 이전 시도에서 처치한 적 복구
            Assert.AreEqual(1, puzzle.TurnNumber); // 턴과 적 상태가 새 전투로 초기화
            VerifyDebugControls(puzzle, health, entryHealth, skill); // 새 전투에서 실제 개발 검증 패널 확인
            yield return new ExitPlayMode(); // 에디터 모드 복귀
        } // 전투 턴 검증 끝

        private static EnemyHudView[] VisibleCards() => Object.FindObjectsByType<EnemyHudView>(FindObjectsSortMode.None).OrderBy(view => view.transform.GetSiblingIndex()).ToArray(); // 활성 카드의 화면 배치 순서

        private static BoardPosition[] LockedGems(Board board) => Enumerable.Range(0, board.CellCount).Select(board.FromIndex).Where(board.IsLocked).ToArray(); // 잠긴 실제 보석 위치 목록

        private static void VerifyDebugControls(PuzzleManager puzzle, TMP_Text health, string entryHealth, Button skill) // 전투 관리자 경유 개발 기능 검증
        { // 실제 디버그 패널 검사 시작
            PressDebug(BattleDebugCommand.PlayerHpDown); // 플레이어 체력을 100 낮추는 버튼
            Assert.AreNotEqual(entryHealth, health.text); // 메인 실제 체력 갱신
            PressDebug(BattleDebugCommand.PlayerHpUp); // 낮춘 메인 체력을 다시 회복
            Assert.AreEqual(entryHealth, health.text); // 플레이어 원래 체력 복구
            var target = VisibleCards()[0]; // 현재 공격 대상인 왼쪽 적
            PressDebug(BattleDebugCommand.TargetHpDown); // 공격 대상 체력 조정
            Assert.AreEqual("HP 400 / 500", Label(target, "HpLabel")); // 선택한 적의 실제 체력 갱신
            PressDebug(BattleDebugCommand.CountDown); // 현재 공격 대상의 행동 카운트 조정
            Assert.AreEqual("행동까지 1턴", Label(target, "CountLabel")); // 임시 카운트 HUD 적용
            PressDebug(BattleDebugCommand.CooldownUp); // 파티 스킬 쿨타임 강제 적용
            Assert.IsFalse(skill.interactable); // 쿨타임이 있는 스킬 사용 금지
            PressDebug(BattleDebugCommand.CooldownDown); // 해당 준비 시간을 차감
            Assert.IsTrue(skill.interactable); // 쿨타임이 0인 스킬 사용 가능
            PressDebug(BattleDebugCommand.ForceTurn); // 플레이어와 적 단계를 모두 진행
            Assert.AreEqual(2, puzzle.TurnNumber); // 실제 BattleManager로 다음 턴 진입
            Assert.AreNotEqual(entryHealth, health.text); // 준비된 적의 실제 공격 실행
            PressDebug(BattleDebugCommand.AddEnemy); // 검증 배치에 적 한 마리 추가
            Assert.AreEqual(4, VisibleCards().Length); // 다섯 자리 한도 내 실제 새 적 배치
            PressDebug(BattleDebugCommand.ForceDefeat); // 강제 패배 처리
            Assert.That(GameObject.Find("WaveCount").GetComponent<TMP_Text>().text, Does.Contain("패배")); // 공통 패배 화면 반영
            Assert.IsFalse(puzzle.CanAct); // 강제 패배도 보석 입력 잠금
            GameObject.Find("PreviewReset").GetComponent<Button>().onClick.Invoke(); // 패배 후 실제 재도전
            PressDebug(BattleDebugCommand.ForceVictory); // 재도전 중 강제 승리 처리
            Assert.That(GameObject.Find("WaveCount").GetComponent<TMP_Text>().text, Does.Contain("승리")); // 공통 승리 화면 반영
            Assert.IsFalse(puzzle.CanAct); // 강제 승리도 보석 입력 잠금
        } // 실제 디버그 패널 검사 끝

        private static void PressDebug(BattleDebugCommand command) // 이름으로 실제 개발 버튼을 찾아 실행
        { // 디버그 버튼 클릭 시작
            var button = GameObject.Find($"Debug{command}").GetComponent<Button>(); // 씬에 만들어진 디버그 버튼
            Assert.IsTrue(button.interactable); // 활성 상태의 버튼인지 확인
            button.onClick.Invoke(); // 실제 배선된 입력을 호출
        } // 디버그 버튼 클릭 끝

        private static string Label(EnemyHudView card, string name) => card.transform.Find(name).GetComponent<TMP_Text>().text; // 실제 카드의 글자 읽기
    } // 통합 검증 끝
} // 테스트 영역 끝

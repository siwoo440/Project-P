using System.Collections; // Unity 플레이 모드와 보드 보충 대기
using NUnit.Framework; // 무지개 스킬 전투 상태 검사
using ProjectP.Core; // 개발 씬과 실제 게임 데이터
using ProjectP.Data; // 테스트용 편성과 적 설정
using ProjectP.Gameplay.Battle; // 무지개 스킬과 전투 턴 상태
using ProjectP.Gameplay.Puzzle; // 보석 칸과 실제 입력 경로
using UnityEditor.SceneManagement; // 실제 퍼즐 개발 씬 열기
using UnityEngine; // 씬에서 퍼즐 조회와 대기 시간
using UnityEngine.SceneManagement; // 편집기 초기화 뒤 개발 씬 확인
using UnityEngine.TestTools; // 실제 플레이 모드 전환

namespace ProjectP.Tests.EditMode // 무지개 보석 통합 검사 영역
{ // 통합 검사 시작
    public sealed class RainbowBattleTests // 무지개 스킬 선택과 턴 진행 검사
    { // 무지개 전투 검사 시작
        [UnityTest] // 실제 보석 클릭과 세 칸 연결 검사
        public IEnumerator RainbowSkills_UseSelectedEffectsAndFinishAfterRefill() // 선택한 효과와 보충 이후 승리 확인
        { // 실제 퍼즐 입력 검사 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Dev/Dev_PuzzleTest.unity"); // 실제 퍼즐 보드가 있는 개발 씬
            yield return new EnterPlayMode(); // Boot와 퍼즐 시작 처리
            var sceneDeadline = Time.realtimeSinceStartup + 30f; // 개발 씬 준비 시간 상한
            while ((!GameServices.IsReady || SceneManager.GetActiveScene().name != SceneNames.DevPuzzleTest) && Time.realtimeSinceStartup < sceneDeadline) // Boot에서 개발 씬까지 대기
            { // 씬 대기 시작
                yield return null; // 다음 프레임 대기
            } // 씬 대기 끝
            Assert.AreEqual(SceneNames.DevPuzzleTest, SceneManager.GetActiveScene().name); // 실제 개발 퍼즐 씬 확인
            yield return null; // 퍼즐의 Start 실행 대기

            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 실제 씬의 퍼즐 조작 대상
            Assert.IsNotNull(puzzle); // 씬에 연결한 퍼즐 관리자 확인
            Assert.IsNotNull(puzzle.Board); // 보석 연결 전에 초기 보드 확인
            puzzle.AutoNextTurn = false; // 전투 관리자가 다음 턴을 진행하는 설정
            var database = GameServices.Data.Database; // 실제 캐릭터와 적 데이터
            var save = new SaveData(); // 게임 저장과 분리한 테스트 편성
            CharacterRoster.AddStartingCharacters(save, database.Characters); // 기본 캐릭터 보유 데이터 구성
            Assert.IsTrue(PartyFormation.TryCreateSnapshot(database, save, "CH001", new[] { "CH006", "CH009", "CH013" }, out var party, out _)); // 정식 편성 검증
            party.main.physicalAttack = 60; // 클릭 뒤 첫 번째 적 생존용 공격력
            party.main.magicAttack = 700; // 궁극기의 전체 처치용 공격력
            var enemy = database.GetEnemy("EN001"); // 같은 체력으로 배치할 적
            using (var battle = new BattleManager(puzzle, database)) // 개발 퍼즐과 실제 전투의 이벤트 연결
            { // 전투 확인 시작
                Assert.AreEqual(5, RainbowGemSkills.ClickSkills.Count); // 클릭 스킬 선택지 다섯 개
                Assert.AreEqual(5, RainbowGemSkills.UltimateSkills.Count); // 궁극기 선택지 다섯 개
                Assert.AreEqual(0, battle.RainbowClickSkillIndex); // 클릭 스킬 기본값 확인
                Assert.AreEqual(0, battle.RainbowUltimateSkillIndex); // 궁극기 기본값 확인
                Assert.IsTrue(battle.TrySelectRainbowSkill(false, 4)); // 전투 전 공격과 보호막 선택
                Assert.IsFalse(battle.TrySelectRainbowSkill(false, 5)); // 범위 밖 스킬 선택 거부
                battle.StartBattle(party, new[] { enemy, enemy }, seed: 231); // 실제 보석과 적 두 마리 생성
                Assert.IsTrue(battle.TrySelectRainbowSkill(true, 2)); // 플레이어 입력 중 전체 공격 궁극기 선택
                var encounter = battle.Encounter; // 실제 체력과 승패 상태
                var first = new BoardPosition(0, 0); // 클릭과 궁극기에 쓸 첫 칸
                var second = new BoardPosition(0, 1); // 인접한 두 번째 칸
                var third = new BoardPosition(0, 2); // 인접한 세 번째 칸
                var healthBefore = encounter.EnemyHp(0); // 피해 전 첫 번째 적 체력
                var shieldBefore = encounter.Player.Shield; // 보호막 효과 적용 전 수치
                puzzle.Board[first] = GemType.Rainbow; // 클릭할 무지개 보석 한 칸
                Assert.IsTrue(puzzle.BeginConnection(first)); // 실제 보석 누르기 처리
                puzzle.EndConnection(false, allowSingleRainbow: true); // 실제 단일 보석 클릭 확정
                Assert.That(encounter.EnemyHp(0), Is.LessThan(healthBefore)); // 선택 대상의 클릭 피해 확인
                Assert.That(encounter.Player.Shield, Is.GreaterThan(shieldBefore)); // 선택한 스킬의 보호막 효과 확인
                Assert.AreEqual(healthBefore, encounter.EnemyHp(1)); // 단일 공격의 다른 적 체력 유지
                yield return WaitForRefill(puzzle); // 첫 보드 보충 완료 대기
                Assert.AreEqual(BattleTurnPhase.Enemy, encounter.Turns.Phase); // 클릭 처리가 소비한 플레이어 턴
                Assert.IsTrue(battle.TryAdvance()); // 적 단계 이후 새 플레이어 턴 진행

                puzzle.Board[first] = GemType.Rainbow; // 궁극기의 첫 무지개 보석
                puzzle.Board[second] = GemType.Rainbow; // 궁극기의 두 번째 무지개 보석
                puzzle.Board[third] = GemType.Rainbow; // 궁극기의 세 번째 무지개 보석
                var outcomeAtActivation = BattleOutcome.Defeat; // 궁극기 콜백 확인용 초기값
                var selectionLocked = false; // 보석 처리 중 변경 차단 확인용 값
                puzzle.RainbowSkillActivated += ultimate => // 실제 궁극기 효과 직후 전투 상태 기록
                { // 궁극기 콜백 시작
                    if (!ultimate) return; // 클릭 스킬 콜백 제외
                    outcomeAtActivation = encounter.Outcome; // 보충 전 승패 미확정 상태
                    selectionLocked = !battle.TrySelectRainbowSkill(true, 1); // 처리 중 선택 변경 거부 여부
                }; // 궁극기 콜백 끝
                Assert.IsTrue(puzzle.BeginConnection(first)); // 궁극기 드래그 시작
                Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(second)); // 두 번째 무지개 보석 연결
                Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(third)); // 세 번째 무지개 보석 연결
                puzzle.EndConnection(false); // 세 보석의 실제 궁극기 확정
                Assert.AreEqual(0m, encounter.EnemyHp(0)); // 궁극기의 첫 번째 적 처치
                Assert.AreEqual(0m, encounter.EnemyHp(1)); // 궁극기의 두 번째 적 처치
                Assert.AreEqual(BattleOutcome.InProgress, outcomeAtActivation); // 효과 적용 시 승리 미확정
                Assert.IsTrue(selectionLocked); // 처리 중 궁극기 변경 거부
                Assert.AreEqual(2, battle.RainbowUltimateSkillIndex); // 확정한 궁극기 선택 유지
                yield return WaitForRefill(puzzle); // 마지막 보드 보충 완료 대기
                Assert.AreEqual(0, puzzle.Board.Count(GemType.Rainbow)); // 사용한 무지개 보석 세 개 소모
                Assert.AreEqual(BattleOutcome.Victory, encounter.Outcome); // 보충 이후 승리 최종 확정
            } // 전투 확인 끝
            yield return new ExitPlayMode(); // 실제 퍼즐 씬 플레이 종료
        } // 실제 퍼즐 입력 검사 끝

        private static IEnumerator WaitForRefill(PuzzleManager puzzle) // 제거와 보충 연출 완료 대기
        { // 보충 대기 시작
            var deadline = Time.realtimeSinceStartup + 10f; // 보충 완료 제한 시간
            while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) // 보충 중 다음 프레임 대기
            { // 보충 상태 대기 시작
                yield return null; // 다음 프레임 대기
            } // 보충 상태 대기 끝
            Assert.IsFalse(puzzle.IsResolving); // 보드가 정리된 상태 확인
        } // 보충 대기 끝
    } // 무지개 전투 검사 끝
} // 통합 검사 끝

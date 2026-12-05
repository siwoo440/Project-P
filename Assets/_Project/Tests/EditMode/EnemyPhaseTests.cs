using System; // 테스트 전투용 난수와 소수점 계산
using System.Collections; // Unity 에셋 테스트 반환 형식
using System.Collections.Generic; // 실행한 적 행동과 보드 효과 기록
using NUnit.Framework; // 적 단계와 재도전 규칙 검증
using ProjectP.Data; // 실사용 적과 스킬 정의
using ProjectP.Gameplay.Battle; // 전투 턴과 승패 상태
using ProjectP.Gameplay.Puzzle; // 보석 잠금과 낙하 규칙
using UnityEditor; // 테스트용 게임 데이터베이스 조회
using UnityEngine.TestTools; // Unity 에셋 테스트 구분

namespace ProjectP.Tests.EditMode // 적 단계 검증 영역
{ // 적 단계 테스트 시작
    public sealed class EnemyPhaseTests // 적 공격·보드 잠금·재도전 검증
    { // 테스트 클래스 시작
        [UnityTest] // 실제 적 데이터와 행동 순서로 검증
        public IEnumerator EnemyTurn_UsesReadyActionsLeftToRightAndKeepsDistinctEffects() // 피해·보드 잠금·지속 피해 적용 확인
        { // 실제 적 행동 검사 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset"); // 실사용 적 에셋
            var seeds = new[] { new BattleEnemySeed(database.GetEnemy("EN001")), new BattleEnemySeed(database.GetEnemy("EN002")), new BattleEnemySeed(database.GetEnemy("EN003")) }; // 공격형·마법형·방해형 배치
            var stats = new CharacterStats(5000, 0, 0, 100, 50); // 방어와 저항이 서로 다른 메인
            var battle = new BattleEncounter(stats, seeds, 2, new Random(3)); // 6턴 동안 관찰할 전투
            var acted = new List<int>(); // 이번 턴 행동한 적 순번
            var effects = new List<EnemySkillData>(); // 실제 실행한 보드 방해 에셋
            for (var turn = 1; turn <= 6; turn++) // 각 적의 행동 패턴에 도달할 턴 수
            { // 적 단계 진행 시작
                Assert.IsTrue(battle.StartPlayerTurn()); // 다음 플레이어 입력 단계
                Assert.IsTrue(battle.Turns.BeginPlayerAction()); // 보석 경로를 확정한 상태
                Assert.IsFalse(battle.ExecuteEnemyPhase(effects.Add, acted.Add)); // 보드 갱신 전에는 행동 금지
                Assert.IsTrue(battle.FinishPlayerAction()); // 낙하·보충 완료 신호
                var before = battle.PlayerHp; // 적 행동 전 메인 체력
                Assert.IsTrue(battle.ExecuteEnemyPhase(effects.Add, acted.Add)); // 준비된 공격·상태·보드 효과 실행
                if (turn == 2) // 공격형과 방해형이 처음 동시에 준비되는 턴
                { // 동시 적 행동 검증 시작
                    CollectionAssert.AreEqual(new[] { 0, 2 }, acted); // 왼쪽에서 오른쪽으로 실행
                    var attacker = database.GetEnemy("EN001"); // 일반 공격의 데이터
                    var disrupter = database.GetEnemy("EN003"); // 약공격의 데이터
                    var physical = EnemyDamagePreview.Calculate(attacker.BaseStats, stats, attacker.ActionPattern[0].DamageType, attacker.ActionPattern[0].PowerMultiplier); // 실제 물리 피해 계산
                    var other = EnemyDamagePreview.Calculate(disrupter.BaseStats, stats, disrupter.ActionPattern[0].DamageType, disrupter.ActionPattern[0].PowerMultiplier); // 방해형 약공격의 개별 배율
                    Assert.AreEqual(Math.Floor(before - physical - other), battle.PlayerHp); // 개별 보정과 적 행동 종료 시 체력 확정
                } // 동시 적 행동 검증 끝
                acted.Clear(); // 다음 턴의 실행 기록 초기화
            } // 적 단계 진행 끝

            Assert.AreEqual(1, effects.Count); // 방해 행동이 한 번 실행됨
            Assert.AreEqual((2, 1), (effects[0].BoardCellCount, effects[0].DurationTurns)); // 스킬에 적힌 잠금 수와 지속 턴
            var beforeDot = battle.PlayerHp; // 마법형 디버프가 아직 발동하기 전 체력
            Assert.IsTrue(battle.StartPlayerTurn()); // 지속 피해가 발동하는 다음 플레이어 턴
            Assert.AreEqual(beforeDot - 12m, battle.PlayerHp); // 에셋의 고정 지속 피해 적용
            yield break; // 실제 데이터 검증 종료
        } // 실제 적 행동 검사 끝

        [UnityTest] // 방 진입 직전 체력 복구와 처치 후 행동 중단 확인
        public IEnumerator EnemyTurn_StopsOnDefeatAndNewAttemptRestoresEntryHealth() // 패배한 전투의 시작 값 복원
        { // 재도전 검사 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset"); // 실제 공격 적 에셋
            var enemy = new BattleEnemySeed(database.GetEnemy("EN001")); // 첫 행동 피해가 진입 HP보다 큰 적
            var enemies = new[] { enemy, enemy }; // 같은 턴에 준비되는 적 두 마리
            var stats = new CharacterStats(100, 0, 0, 0, 0); // 최대 체력 100의 테스트 메인
            var battle = new BattleEncounter(stats, enemies, 2, new Random(1), initialPlayerHp: 40m); // 방 진입 직전 체력 40 사본
            var acted = new List<int>(); // 실제로 행동한 적 순번
            for (var turn = 0; turn < 2; turn++) // 적이 준비될 두 턴 진행
            { // 공격 준비 진행 시작
                battle.StartPlayerTurn(); // 입력 턴 시작
                battle.Turns.BeginPlayerAction(); // 플레이어 턴 넘기기
                battle.FinishPlayerAction(); // 적 카운트 감소
                battle.ExecuteEnemyPhase(onAction: acted.Add); // 실제 적 행동 처리
            } // 공격 준비 진행 끝

            CollectionAssert.AreEqual(new[] { 0 }, acted); // 첫 적의 치명타 뒤 나머지 적 행동 정지
            Assert.AreEqual(BattleOutcome.Defeat, battle.Outcome); // HP 0으로 즉시 패배 판정
            Assert.IsFalse(battle.StartPlayerTurn()); // 패배 이후 턴 진행 차단
            var retry = new BattleEncounter(stats, enemies, 2, new Random(2), initialPlayerHp: 40m); // 같은 방의 새 전투와 시작 체력
            Assert.AreEqual(40m, retry.PlayerHp); // 최대 체력 대신 진입 직전 체력 복구
            Assert.AreEqual(2, retry.EnemyAction(0).RemainingTurns); // 적의 이전 패턴과 행동 카운트 초기화
            Assert.AreEqual(BattleOutcome.InProgress, retry.Outcome); // 새 전투는 다시 조작 가능
            yield break; // 재도전 효과 검증 종료
        } // 재도전 검사 끝

        [UnityTest] // 카탈로그의 다섯 챕터 구조를 실제 에셋으로 검증
        public IEnumerator ChapterCatalog_HasFiveStagesAndOneBossInEachChapter() // 등록된 스테이지 수와 보스 방 확인
        { // 전체 카탈로그 검증 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset"); // 실제 Boot 카탈로그
            Assert.AreEqual(25, database.Stages.Count); // 전체 25개 스테이지 수
            var unlocks = new HashSet<string>(); // 각 챕터의 독립 캐릭터 해금 식별자
            for (var chapter = 1; chapter <= 5; chapter++) // 다섯 챕터의 스테이지 확인
            { // 개별 챕터 검사 시작
                var current = System.Linq.Enumerable.Where(database.Stages, stage => stage.ChapterNumber == chapter); // 이 챕터의 등록 목록
                Assert.AreEqual(5, System.Linq.Enumerable.Count(current)); // 챕터별 다섯 스테이지 확인
                var boss = System.Linq.Enumerable.Single(current, stage => stage.BossRoom != null); // 챕터의 유일한 보스 스테이지
                Assert.AreEqual(5, boss.StageIndexInChapter); // 다섯 번째에 배치된 챕터 보스
                Assert.IsNotNull(boss.ArrivalStory); // 첫 입구의 지역 진입 장면
                Assert.IsNotNull(boss.CoreStory); // 보스 전투 뒤 핵심 회복 장면
                Assert.IsFalse(boss.ChapterUnlock.StartsUnlocked); // 처음에는 잠긴 해금 후보
                Assert.IsTrue(unlocks.Add(boss.ChapterUnlock.Id)); // 챕터마다 중복 없는 신규 캐릭터
                for (var seed = 0; seed < 8; seed++) // 여러 시드에서 생성과 연결 조건 검증
                { // 실제 보스 방과 직전 사건 방 검사 시작
                    var map = ProjectP.Gameplay.Room.StageMapGenerator.Generate(seed, boss.MinRoomCount, boss.MaxRoomCount, boss.RoomPool, boss.RespawnChance, boss.BossRoom, false, boss.BossApproachEvent); // 현재 챕터의 실제 방 풀 적용
                    var goal = map.rooms[map.goalRoomId]; // 보스를 배치한 목표 끝방
                    Assert.AreEqual(RoomType.Boss, goal.roomType); // 보스 위치와 방 타입 확인
                    Assert.AreEqual(EnemyRank.Boss, database.GetEnemy(goal.enemyIds[0]).Rank); // 연결된 실제 챕터 보스 원본
                    Assert.AreEqual(RoomType.Event, map.rooms[goal.connectedRoomIds[0]].roomType); // 사건 해결을 먼저 해야 하는 직접 경로
                } // 실제 보스 방과 직전 사건 방 검사 끝
            } // 개별 챕터 검사 끝
            yield break; // 카탈로그 검증 종료
        } // 전체 카탈로그 검증 끝

        [UnityTest] // 보스 원본의 실제 두 페이즈 전투 검증
        public IEnumerator BossPhase_UsesStrictThresholdAndExecutesTheAnnouncedPatterns() // 페이즈 경계와 특수 행동 확인
        { // 보스 전투 규칙 검사 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset"); // Boot에서 사용하는 에셋
            var boss = database.GetEnemy("BOSS_CH1_01"); // 첫 챕터 보스 원본
            Assert.AreEqual((3000, 150, 130, 80, 80, 2), (boss.BaseStats.MaxHp, boss.BaseStats.PhysicalAttack, boss.BaseStats.MagicAttack, boss.BaseStats.Defense, boss.BaseStats.Resistance, boss.BaseActionCount)); // 기획서 프로토타입 값
            var companion = new BattleEnemySeed(100, 99, 1); // 검증에서 행동하지 않는 배치 대상
            var enemies = new[] { new BattleEnemySeed(boss), companion, companion, companion, companion }; // 보스를 포함한 최대 다섯 적
            var battle = new BattleEncounter(5000, enemies, 2, new Random(5)); // 전투 행동이 모두 드러날 높은 체력
            Assert.AreEqual(5, battle.EnemyCount); // 보스와 나머지 적의 공통 배치 상한
            var actions = new List<EnemySkillData>(); // 보스가 실제 실행한 보드 방해 목록
            var state = battle.EnemyAction(0); // 보스의 현재 행동과 페이즈
            for (var turn = 0; turn < 4; turn++) PassBossTurn(battle, actions); // 1페이즈의 일격과 보드 잠금 진행
            Assert.AreEqual((2, 1), (actions[0].BoardCellCount, actions[0].DurationTurns)); // 기본 잠금 강도
            battle.ApplyEnemyStatus(0, BattleStatusKind.DamageOverTime, 1500m, 1); // 다음 턴에 정확히 체력 절반만큼 피해
            PassBossTurn(battle, actions); // 지속 피해 발동과 행동 카운트 한 칸 감소
            Assert.AreEqual(1, state.Phase); // 경계 체력일 때 첫 페이즈 유지
            battle.ApplyEnemyStatus(0, BattleStatusKind.DamageOverTime, 1m, 1); // 경계를 처음 넘는 한 점의 지속 피해
            Assert.IsTrue(battle.StartPlayerTurn()); // 다음 플레이어 턴의 실제 지속 피해 발동
            Assert.AreEqual((2, 0, 1), (state.Phase, state.PatternIndex, state.RemainingTurns)); // 카운트 유지와 강화 패턴 첫 행동
            Assert.IsTrue(battle.Turns.BeginPlayerAction()); // 강화 방해를 실행할 플레이어 행동
            Assert.IsTrue(battle.FinishPlayerAction()); // 카운트가 0인 적 차례로 이동
            Assert.IsTrue(battle.ExecuteEnemyPhase(actions.Add)); // 두 번째 페이즈의 보드 방해 실행
            Assert.AreEqual((4, 2), (actions[1].BoardCellCount, actions[1].DurationTurns)); // 실제 강화 잠금 수와 지속 턴
            PassBossTurn(battle, actions); // 보스의 강공격 대기
            PassBossTurn(battle, actions); // 보스의 강공격 실행
            PassBossTurn(battle, actions); // 다음 특수 공격 대기
            var before = battle.PlayerHp; // 특수 공격 전 메인 체력
            var special = boss.PatternForPhase(state.Phase)[state.PatternIndex]; // 현재 예고된 마지막 행동
            Assert.AreEqual("BOSS_SKILL_CH1_05", special.Id); // 보스 특수 공격 예고
            PassBossTurn(battle, actions); // 같은 배율과 피해 유형의 실제 실행
            var damage = EnemyDamagePreview.Calculate(boss.BaseStats, new CharacterStats(5000, 0, 0, 0, 0), special.DamageType, special.PowerMultiplier); // 예상 마법 피해 산출
            Assert.AreEqual(Math.Floor(before - damage), battle.PlayerHp); // 예고와 실제 특수 공격 수치 일치
            Assert.AreEqual(BattleOutcome.InProgress, battle.Outcome); // 페이즈와 패턴 진행으로 인한 종료 없음
            yield break; // 원본 보스 전투 검증 종료
        } // 보스 전투 규칙 검사 끝

        private static void PassBossTurn(BattleEncounter battle, List<EnemySkillData> actions) // 보드 없이 턴 넘기기의 실제 단계 진행
        { // 검증용 전투 한 턴 시작
            Assert.IsTrue(battle.StartPlayerTurn()); // 실제 전투의 플레이어 턴 열기
            Assert.IsTrue(battle.Turns.BeginPlayerAction()); // 턴 넘기기로 행동 시작
            Assert.IsTrue(battle.FinishPlayerAction()); // 플레이어 처리 후 행동 카운트 차감
            Assert.IsTrue(battle.ExecuteEnemyPhase(actions.Add)); // 준비된 보스 행동과 보드 효과 실행
        } // 검증용 전투 한 턴 끝

        [Test] // 잠금 효과와 보드 이동 시점 검증
        public void BoardLock_PreventsSelectionAndMovesWithTheGemUntilTurnEnd() // 잠금 유지·낙하·만료 검사
        { // 보석 잠금 검사 시작
            var board = new Board(3, 2); // 낙하 비교용 작은 보드
            var high = new BoardPosition(1, 0); // 아래 칸이 비면 떨어질 보석
            var low = new BoardPosition(0, 0); // 잠금 보석의 새 위치
            var side = new BoardPosition(1, 1); // 잠금 보석의 이웃
            board.SetLockTurns(high, 1); // 다음 플레이어 턴 동안 잠금
            var path = new ConnectionPath(board); // 실제 경로 입력 모델
            Assert.AreEqual(ConnectionResult.Locked, path.Begin(high)); // 잠금 보석에서 경로 시작 불가
            Assert.AreEqual(ConnectionResult.Added, path.Begin(side)); // 옆 일반 칸의 경로 시작
            Assert.AreEqual(ConnectionResult.Locked, path.TryAdd(high)); // 진행 중인 경로에 잠금 보석 추가 불가
            BoardGravity.Collapse(board, new[] { low }, () => GemType.Balance); // 아래에서 제거한 보석의 빈칸 채움
            Assert.IsTrue(board.IsLocked(low)); // 잠금 상태가 보석과 함께 아래로 이동
            Assert.IsFalse(board.IsLocked(high)); // 이전 칸의 보충 보석은 잠금 없음
            Assert.IsTrue(board.AdvanceLocks()); // 플레이어 행동 뒤 지속 턴 감소와 만료
            Assert.AreEqual(ConnectionResult.Added, path.Begin(low)); // 해제된 보석에서 다음 턴 경로 허용
        } // 보석 잠금 검사 끝

        [Test] // 잠금 대상과 스킬 변환 우선순위 검사
        public void BoardLock_SkipsSpecialAndAlreadyLockedGemsDuringSelection() // 보드 방해의 후보 규칙 확인
        { // 잠금 대상 검사 시작
            var board = new Board(1, 3); // 일반 보석 후보가 세 칸인 보드
            var special = new BoardPosition(0, 0); // 잠금 대상에서 제외할 강화 보석
            var existing = new BoardPosition(0, 1); // 이전 잠금 보석
            var ordinary = new BoardPosition(0, 2); // 실제 잠금 가능한 유일한 보석
            board.SetSpecial(special, true); // 강화 상태 부여
            board.SetLockTurns(existing, 2); // 이전에 적용된 더 긴 잠금
            Assert.AreEqual(1, BoardSkillChanges.LockRandomNormalGems(board, 2, 1, new Random(4))); // 후보 부족 시 가능한 일반 칸만 잠금
            Assert.IsFalse(board.IsLocked(special)); // 강화 보석 보호
            Assert.AreEqual(2, board.LockTurns(existing)); // 기존 잠금의 기간 보존
            Assert.IsTrue(board.IsLocked(ordinary)); // 일반 후보에 잠금 적용
            Assert.AreEqual(0, BoardSkillChanges.Apply(board, SkillEffectKind.CreateGems, 3, GemType.Physical, GemType.Magic, new Random(1))); // 잠금 보석과 강화 보석의 변환 방지
        } // 잠금 대상 검사 끝
    } // 테스트 클래스 끝
} // 적 단계 테스트 끝

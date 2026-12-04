using System; // 검증용 난수
using System.Collections.Generic; // 턴 시작 순서 기록
using NUnit.Framework; // 전투 규칙 검증
using ProjectP.Data; // 보석 종류
using ProjectP.Gameplay.Battle; // 전투 턴과 대상 규칙
using ProjectP.Gameplay.Puzzle; // 경로 효과의 순서 목록

namespace ProjectP.Tests.EditMode // 턴 진행 테스트 영역
{ // 테스트 영역 시작
    public class TurnManagerTests // 턴과 경로 도중 대상 변경 검증
    { // 테스트 클래스 시작
        [Test] // 정상 플레이어 턴 순서 검증
        public void PlayerTurn_AppliesStartStepsAndOnlyEndsAfterResolution() // 시작 처리와 종료 시점
        { // 턴 진행 검증 시작
            var turn = new TurnManager(); // 새 전투 턴 상태
            var steps = new List<TurnStartStep>(); // 호출된 턴 시작 순서
            Assert.IsTrue(turn.StartPlayerTurn(steps.Add, () => true)); // 첫 시작 처리
            CollectionAssert.AreEqual(new[] { TurnStartStep.ClearShield, TurnStartStep.ApplyStatuses, TurnStartStep.CheckOutcome, TurnStartStep.ExpireStatuses, TurnStartStep.TickCooldowns, TurnStartStep.ApplyPassives, TurnStartStep.PrepareFever }, steps); // 기획서 순서
            Assert.AreEqual(BattleTurnPhase.PlayerInput, turn.Phase); // 시작 효과 처리 후 입력
            Assert.IsFalse(turn.StartPlayerTurn(steps.Add, () => true)); // 기존 입력 턴의 중복 시작 거부
            Assert.IsFalse(turn.FinishPlayerAction(true)); // 경로 확정 전에는 적 단계로 이동 불가
            Assert.IsTrue(turn.BeginPlayerAction()); // 확정된 경로의 처리 시작
            Assert.AreEqual(BattleTurnPhase.ResolvingPlayer, turn.Phase); // 낙하·보충까지 처리 중 단계
            Assert.IsFalse(turn.CompleteEnemyPhase()); // 처리 중인 플레이어 턴을 건너뛰지 않음
            Assert.IsTrue(turn.FinishPlayerAction(true)); // 경로 효과와 보드 갱신 완료
            Assert.AreEqual(BattleTurnPhase.Enemy, turn.Phase); // 이제 적 단계 시작
            Assert.IsTrue(turn.CompleteEnemyPhase()); // 적 단계 완료
            Assert.IsTrue(turn.StartPlayerTurn(steps.Add, () => true)); // 다음 플레이어 턴
            Assert.AreEqual(2, turn.Number); // 턴 번호 증가
        } // 턴 진행 검증 끝

        [Test] // 턴 시작 중 처치 검증
        public void StartTurn_EndsBeforeCooldownAndFeverWhenNoOneCanContinue() // 상태 효과 이후 전투 종료
        { // 조기 종료 검증 시작
            var turn = new TurnManager(); // 새 턴 상태
            var steps = new List<TurnStartStep>(); // 실행한 단계 기록
            Assert.IsFalse(turn.StartPlayerTurn(steps.Add, () => false)); // 상태 효과 뒤 전투 종료 확인
            CollectionAssert.AreEqual(new[] { TurnStartStep.ClearShield, TurnStartStep.ApplyStatuses, TurnStartStep.CheckOutcome }, steps); // 종료 확인까지만 실행
            Assert.AreEqual(BattleTurnPhase.Ended, turn.Phase); // 플레이어 입력 잠금
        } // 조기 종료 검증 끝

        [Test] // 경로 중 적 전멸 검증
        public void GemPath_RetargetsAfterLethalDamageAndKeepsHealingAfterLastEnemy() // 초과 피해 미이전과 남은 회복 처리
        { // 경로 피해 검증 시작
            var enemies = new[] { new BattleEnemySeed(10, 2, 1), new BattleEnemySeed(15, 2, 1) }; // 서로 다른 체력의 적 두 마리
            var battle = new BattleEncounter(100, enemies, 2, new Random(17)); // 결정적인 테스트 전투
            Assert.IsTrue(battle.StartPlayerTurn()); // 첫 플레이어 턴 시작
            battle.ApplyPlayerDamage(20m); // 회복을 확인할 메인 현재 체력 마련
            Assert.IsTrue(battle.TrySelectTarget(1)); // 두 번째 적 직접 선택
            Assert.IsTrue(battle.Turns.BeginPlayerAction()); // 경로 결과 적용 시작
            Assert.IsFalse(battle.TrySelectTarget(0)); // 같은 경로 처리 중 수동 대상 변경 거부
            battle.ApplyGemEffects(new EffectSummary(new[] { Damage(20m), Damage(7m), Damage(3m), Damage(60m), Heal(12m) })); // 첫 대상 처치·대상 변경·마지막 이후 회복
            Assert.AreEqual(0m, battle.EnemyHp(1)); // 직접 선택한 적 처치
            Assert.AreEqual(0m, battle.EnemyHp(0)); // 다음 효과들로 생존 적 처치
            Assert.AreEqual(-1, battle.TargetIndex); // 전멸 후 대상 없음
            Assert.AreEqual(92m, battle.PlayerHp); // 마지막 처치 이후 회복도 적용
            Assert.IsTrue(battle.FinishPlayerAction()); // 보드 보충을 마친 뒤에만 승리 단계 도달
            Assert.AreEqual(BattleTurnPhase.Ended, battle.Turns.Phase); // 적 행동 없이 종료
        } // 경로 피해 검증 끝

        [Test] // 초과 피해와 카운트 적용 시점 분리 검증
        public void GemPath_SendsOnlySubsequentDamageToSurvivorBeforeEnemyCountdown() // 초과 피해 방지·보드 처리 순서
        { // 경로와 적 단계 검증 시작
            var enemies = new[] { new BattleEnemySeed(10, 2, 1), new BattleEnemySeed(20, 2, 1) }; // 검증용 적 두 마리
            var battle = new BattleEncounter(100, enemies, 2, new Random(4)); // 새 전투 상태
            Assert.IsTrue(battle.StartPlayerTurn()); // 입력 턴 시작
            Assert.IsTrue(battle.Turns.BeginPlayerAction()); // 연결 확정
            battle.ApplyGemEffects(new EffectSummary(new[] { Damage(21m), Damage(3m) })); // 초과 피해와 후속 피해 분리
            Assert.AreEqual(1, battle.TargetIndex); // 생존한 적으로 즉시 전환
            Assert.AreEqual(17m, battle.EnemyHp(1)); // 후속 피해 3만 생존 적에게 적용
            Assert.AreEqual(2, battle.EnemyAction(1).RemainingTurns); // 보드 처리 종료 전 적 카운트 유지
            Assert.IsTrue(battle.FinishPlayerAction()); // 실제 보드 갱신 완료 신호
            Assert.AreEqual(1, battle.EnemyAction(1).RemainingTurns); // 살아 있는 적만 카운트 차감
            Assert.AreEqual(2, battle.EnemyAction(0).RemainingTurns); // 쓰러진 적의 카운트 유지
            Assert.IsFalse(battle.FinishPlayerAction()); // 완료 신호가 중복돼도 카운트 1회만 차감
        } // 경로와 적 단계 검증 끝

        private static GemEffectEvent Damage(decimal amount) => new GemEffectEvent(0, GemType.Physical, GemEffectKind.PhysicalDamage, amount, 1f); // 피해 효과 테스트 값

        private static GemEffectEvent Heal(decimal amount) => new GemEffectEvent(0, GemType.Heal, GemEffectKind.Heal, amount, 1f); // 회복 효과 테스트 값
    } // 테스트 클래스 끝
} // 테스트 영역 끝

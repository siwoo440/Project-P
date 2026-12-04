using System; // 전투 대상 재지정용 난수
using System.Collections.Generic; // 실제 턴 시작 단계 기록
using NUnit.Framework; // 전투 규칙 검증
using ProjectP.Data; // 방어력과 피해 유형
using ProjectP.Gameplay.Battle; // 전투 체력과 상태 효과
using ProjectP.Gameplay.Puzzle; // 보석 경로 효과

namespace ProjectP.Tests.EditMode // 전투 수치 테스트 영역
{ // 테스트 영역 시작
    public sealed class BattleVitalsTests // 피해·회복·상태 효과 검증
    { // 테스트 클래스 시작
        [Test] // 타입별 방어와 보호막 순서 검사
        public void Damage_UsesTypeThenReductionThenShieldThenMinimum() // 마지막 단계의 최소 피해 검증
        { // 받는 피해 검증 시작
            var target = new BattleVitals(new CharacterStats(100, 0, 0, 100, 25)); // 물리와 마법 저항이 다른 대상
            target.ApplyStatus(BattleStatusKind.DamageReduction, 0.5m, 2); // 받는 피해 절반 감소
            target.AddShield(9m); // 물리 피해 일부를 흡수할 보호막
            Assert.AreEqual(1m, target.TakeDamage(40m, SkillDamageType.Physical)); // 40 × 0.5 × 0.5 − 9
            Assert.AreEqual(99m, target.Hp); // 남은 피해만 체력에서 차감
            Assert.AreEqual(0m, target.Shield); // 소진된 보호막
            Assert.AreEqual(8m, target.TakeDamage(20m, SkillDamageType.Magic)); // 20 × 0.8 × 0.5
            target.AddShield(4m); // 약한 공격을 전부 흡수할 양
            Assert.AreEqual(0m, target.TakeDamage(4m, SkillDamageType.Physical)); // 명중했어도 완전히 흡수
            Assert.AreEqual(3m, target.Shield); // 최소 피해 적용 전 원본 피해만 흡수
            target.ClearShield(); // 흡수 없는 약공격 재현
            Assert.AreEqual(1m, target.TakeDamage(0.8m, SkillDamageType.Physical)); // 비흡수 공격 피해 1 하한
            target.ExpireStatuses(); // 첫 보호 상태 잔여 턴 감소
            target.ExpireStatuses(); // 첫 보호 상태 만료
            target.ApplyStatus(BattleStatusKind.DamageReduction, 1m, 1); // 받는 피해 완전 차단
            Assert.AreEqual(0m, target.TakeDamage(100m, SkillDamageType.Physical)); // 완전 방어의 체력 피해 없음
        } // 받는 피해 검증 끝

        [Test] // 소수점과 죽음의 확정 시점 검사
        public void Vitals_CommitFloorsOnlyAfterBatchAndCannotReviveWithHealing() // 누적과 확정 경계 검증
        { // 체력과 보호막 확정 검증 시작
            var target = new BattleVitals(new CharacterStats(10, 0, 0, 0, 0)); // 최대 체력 10인 대상
            target.AddShield(0.6m); // 첫 보호막 소수점
            target.Commit(finalizeShield: false); // 플레이어 턴 중간에 체력만 확정
            target.AddShield(0.7m); // 같은 턴 두 번째 보호막 소수점
            target.Commit(); // 보호막 획득 묶음 완료
            Assert.AreEqual(1m, target.Shield); // 합산 이후에만 소수점 버림
            target.AddShield(120m); // 최대 체력보다 큰 추가 보호막
            Assert.AreEqual(10m, target.Shield); // 최대 체력의 100% 상한
            target.ClearShield(); // 시작 턴과 같은 보호막 제거
            target.TakeDamage(9.6m, SkillDamageType.Physical); // 체력이 양수 소수점인 경우
            Assert.AreEqual(0.4m, target.Hp); // 묶음 중 생존 체력 유지
            target.Heal(0.35m); // 소수점 회복 합산
            Assert.AreEqual(0.75m, target.Hp); // 중간 체력을 정수로 바꾸지 않음
            target.Commit(); // 턴의 회복과 피해 수치 확정
            Assert.AreEqual(1m, target.Hp); // 0 초과 1 미만 체력의 생존 보정
            target.TakeDamage(1m, SkillDamageType.Magic); // 정확히 0에 도달하는 공격
            target.Heal(10m); // 죽은 뒤 추가 회복 요청
            Assert.AreEqual(0m, target.Hp); // 즉시 사망한 대상의 부활 방지
        } // 체력과 보호막 확정 검증 끝

        [Test] // 중첩 없음·만료·해제 순서 검사
        public void Statuses_RefreshDurationOnlyAndCleanseOldestHarmful() // 유리한 효과와 상태 적용 순서 검증
        { // 상태 규칙 검증 시작
            var target = new BattleVitals(new CharacterStats(100, 0, 0, 0, 0)); // 최대 체력 100인 대상
            target.ApplyStatus(BattleStatusKind.DamageReduction, 0.25m, 2); // 먼저 적용한 유리한 효과
            target.ApplyStatus(BattleStatusKind.AttackModifier, -0.2m, 2); // 가장 먼저 적용한 해로운 효과
            target.ApplyStatus(BattleStatusKind.DamageOverTime, 8m, 1); // 그다음 해로운 효과
            target.ApplyStatus(BattleStatusKind.DamageOverTime, 40m, 2); // 지속 시간만 교체할 재적용
            target.AddShield(10m); // 해제 대상에서 빠지는 보호막
            Assert.IsTrue(target.CleanseOldestHarmful()); // 처음 해로운 공격력 감소만 제거
            Assert.AreEqual(1m, target.AttackMultiplier); // 공격력 감소 해제 확인
            Assert.AreEqual(10m, target.Shield); // 일반 해제로 보호막 유지
            target.ClearShield(); // 턴 시작 순서대로 보호막 제거
            target.ApplyPeriodicDamage(); // 지속 피해 발동
            Assert.AreEqual(94m, target.Hp); // 원래 지속 피해량 8과 남아 있는 감산
            target.ExpireStatuses(); // 1번째 효과 발동 후 턴 차감
            target.ApplyPeriodicDamage(); // 갱신으로 남은 두 번째 발동
            Assert.AreEqual(88m, target.Hp); // 재적용 수치 중첩 없음
            target.ExpireStatuses(); // 두 번째 발동 후 상태 만료
            target.ApplyPeriodicDamage(); // 만료 후에는 추가 피해 없음
            Assert.AreEqual(88m, target.Hp); // 지속 피해 적용 횟수 고정
            Assert.IsFalse(target.CleanseOldestHarmful()); // 남아 있는 해로운 효과 없음
        } // 상태 규칙 검증 끝

        [Test] // 실제 전투 턴 시작에서 양쪽 상태 검증
        public void TurnStart_ProcessesBothSidesBeforeCheckingOutcome() // 보호막 제거와 양쪽 사망의 우선순위 검사
        { // 시작 효과 검증 시작
            var enemy = new BattleEnemySeed(new CharacterStats(8, 0, 0, 0, 0), 3, 1); // 행동이 준비되지 않은 적
            var battle = new BattleEncounter(new CharacterStats(100, 0, 0, 0, 0), new[] { enemy }, 2, new Random(1)); // 새 양측 전투
            battle.Player.AddShield(100m); // 이번 턴 시작에 사라질 메인 보호막
            battle.Player.ApplyStatus(BattleStatusKind.DamageOverTime, 5m, 1); // 플레이어의 시작 지속 피해
            battle.ApplyEnemyStatus(0, BattleStatusKind.DamageOverTime, 10m, 1); // 적을 처치할 시작 지속 피해
            var steps = new List<TurnStartStep>(); // 이후 단계 호출 여부 기록
            Assert.IsFalse(battle.StartPlayerTurn(steps.Add)); // 적을 모두 쓰러뜨려 입력 열지 않음
            Assert.AreEqual(95m, battle.PlayerHp); // 이전 보호막이 지켜주지 않는 지속 피해
            Assert.AreEqual(0m, battle.EnemyHp(0)); // 행동 카운트와 독립된 적 지속 피해
            Assert.AreEqual(-1, battle.TargetIndex); // 지속 피해 처치 시 공격 대상도 정리
            Assert.AreEqual(3, battle.EnemyAction(0).RemainingTurns); // 전투 종료로 적 행동 카운트 유지
            CollectionAssert.AreEqual(new[] { TurnStartStep.ClearShield, TurnStartStep.ApplyStatuses, TurnStartStep.CheckOutcome }, steps); // 상태 발동 이후 단계 중단
        } // 시작 효과 검증 끝

        [Test] // 기존 경로 진입점의 수치 적용 검증
        public void GemPath_PreservesFractionsUntilBoardCompletion() // 경로 내부와 낙하·보충 이후 체력 검사
        { // 보석 피해 확정 검증 시작
            var enemy = new BattleEnemySeed(new CharacterStats(10, 0, 0, 100, 0), 3, 1); // 물리 피해 절반인 적
            var battle = new BattleEncounter(100, new[] { enemy }, 2, new Random(1)); // 경로 검증 전투
            battle.StartPlayerTurn(); // 보석 입력 가능 단계
            battle.Turns.BeginPlayerAction(); // 경로 확정
            var damage = new GemEffectEvent(0, GemType.Physical, GemEffectKind.PhysicalDamage, 19m, 1f); // 방어 적용 뒤 피해 9.5 보석
            battle.ApplyGemEffects(new EffectSummary(new[] { damage })); // 실제 경로 피해 적용
            Assert.AreEqual(0.5m, battle.EnemyHp(0)); // 경로 도중 원래 체력과 생존 유지
            Assert.IsTrue(battle.IsEnemyAlive(0)); // 1 미만 체력이 사망하지 않음
            Assert.IsTrue(battle.FinishPlayerAction()); // 보충이 끝났을 때 체력 확정
            Assert.AreEqual(1m, battle.EnemyHp(0)); // 생존 체력 1로 확정
        } // 보석 피해 확정 검증 끝
    } // 테스트 클래스 끝
} // 테스트 영역 끝

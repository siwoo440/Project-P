using NUnit.Framework; // 적 행동 규칙 검증
using ProjectP.Data; // 공통 능력치와 피해 유형
using ProjectP.Gameplay.Battle; // 적 행동 카운트와 피해 예고

namespace ProjectP.Tests.EditMode // 적 행동 테스트 영역
{ // 테스트 영역 시작
    public class EnemyActionStateTests // 순수 적 행동 상태 검증
    { // 테스트 클래스 시작
        [Test] // 행동 카운트와 단계 진행 검증
        public void Countdown_PreservesPatternUntilReadyAndWrapsAfterCompletion() // 행동 가능 전 유지와 마지막 패턴 순환
        { // 패턴 테스트 시작
            var state = new EnemyActionState(2, 2); // 기본 두 턴과 패턴 두 단계
            Assert.IsFalse(state.TryCompleteAction()); // 행동 가능 전 진행 거부
            state.Tick(); // 첫 번째 카운트 감소
            Assert.AreEqual((1, 0), (state.RemainingTurns, state.PatternIndex)); // 현재 순서 유지
            state.Tick(); // 행동 가능 시점 도달
            state.Tick(); // 0에서 추가 감소 시도
            Assert.AreEqual((0, 0), (state.RemainingTurns, state.PatternIndex)); // 0 이하 감소 방지
            Assert.IsTrue(state.IsReady); // 행동 가능 상태
            Assert.IsTrue(state.TryCompleteAction()); // 예고한 행동 이후 다음 순서
            Assert.AreEqual((2, 1), (state.RemainingTurns, state.PatternIndex)); // 기본 카운트와 다음 순서
            state.Tick(); // 두 번째 행동 전 첫 감소
            state.Tick(); // 두 번째 행동 가능 시점 도달
            Assert.IsTrue(state.TryCompleteAction()); // 패턴 마지막 행동 완료
            Assert.AreEqual((2, 0), (state.RemainingTurns, state.PatternIndex)); // 패턴 첫 단계 복귀
        } // 패턴 테스트 끝

        [Test] // 공격 유형별 피해 미리보기 검증
        public void DamagePreview_UsesDefenseForPhysicalAndResistanceForMagic() // 공격 유형에 맞는 대상 스탯 적용
        { // 피해 예고 테스트 시작
            var enemy = new CharacterStats(500, 100, 60, 26, 21); // 적 기본 능력치
            var player = new CharacterStats(1040, 108, 48, 50, 20); // 방어력과 저항력이 다른 대상
            Assert.AreEqual(80m, EnemyDamagePreview.Calculate(enemy, player, SkillDamageType.Physical, 1.2f)); // 물리 100 × 1.2 × 100 / 150
            Assert.AreEqual(75m, EnemyDamagePreview.Calculate(enemy, player, SkillDamageType.Magic, 1.5f)); // 마법 60 × 1.5 × 100 / 120
            Assert.AreEqual(1m, EnemyDamagePreview.Calculate(enemy, player, SkillDamageType.Physical, 0.001f)); // 명중 피해 최소 1
            Assert.AreEqual(0m, EnemyDamagePreview.Calculate(enemy, player, SkillDamageType.None, 0f)); // 비공격 행동의 수치 피해 없음
        } // 피해 예고 테스트 끝
    } // 테스트 클래스 끝
} // 테스트 영역 끝

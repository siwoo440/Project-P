using System; // 레벨 검증 예외
using NUnit.Framework; // 순수 규칙 검증
using ProjectP.Data; // 캐릭터 능력치 구조

namespace ProjectP.Tests.EditMode // 캐릭터 능력치 테스트
{ // 테스트 영역 시작
    public class CharacterStatsTests // 레벨별 능력치 검증
    { // 테스트 클래스 시작
        [Test] // 기본 능력치와 성장치 합산 검증
        public void AtLevel_AppliesEachGrowthStatOncePerLevel() // 5종 성장 공식 검증
        { // 성장 테스트 시작
            var baseline = new CharacterStats(900, 90, 60, 28, 24); // 기본 능력치
            var growth = new CharacterStats(25, 4, 2, 3, 1); // 레벨당 성장치
            var first = baseline.AtLevel(growth, 1); // 시작 레벨의 능력치
            var fourth = baseline.AtLevel(growth, 4); // 성장 세 번을 반영한 능력치

            Assert.AreEqual((900, 90, 60, 28, 24), (first.MaxHp, first.PhysicalAttack, first.MagicAttack, first.Defense, first.Resistance)); // 시작 레벨은 기본값
            Assert.AreEqual((975, 102, 66, 37, 27), (fourth.MaxHp, fourth.PhysicalAttack, fourth.MagicAttack, fourth.Defense, fourth.Resistance)); // 5종 개별 성장 합산 결과
        } // 성장 테스트 끝

        [Test] // 레벨 경계 검증
        public void AtLevel_RejectsLevelsOutsideOneToThirty() // 잘못된 레벨 거부
        { // 경계 테스트 시작
            var stats = new CharacterStats(900, 90, 60, 28, 24); // 검증용 기본 능력치
            var growth = new CharacterStats(25, 4, 2, 3, 1); // 검증용 레벨당 성장치

            Assert.Throws<ArgumentOutOfRangeException>(() => stats.AtLevel(growth, 0)); // 0레벨 거부
            Assert.DoesNotThrow(() => stats.AtLevel(growth, 30)); // 최대 레벨 허용
            Assert.Throws<ArgumentOutOfRangeException>(() => stats.AtLevel(growth, 31)); // 최대 레벨 초과 거부
        } // 경계 테스트 끝
    } // 테스트 클래스 끝
} // 테스트 영역 끝

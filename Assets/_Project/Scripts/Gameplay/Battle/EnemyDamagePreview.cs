using System; // 피해 하한과 공격 유형 검사
using ProjectP.Data; // 적과 대상의 공통 능력치

namespace ProjectP.Gameplay.Battle // 전투 예고 영역
{ // 전투 예고 시작
    public static class EnemyDamagePreview // 방어 보정을 포함한 피해 예고 계산
    { // 피해 계산 시작
        public static decimal Calculate(CharacterStats enemy, CharacterStats defender, SkillDamageType damageType, float powerMultiplier) // 기획서의 타입별 예상 피해
        { // 피해 예고 시작
            if (damageType == SkillDamageType.None) return 0m; // 비공격 행동에는 피해 없음
            if (float.IsNaN(powerMultiplier) || float.IsInfinity(powerMultiplier) || powerMultiplier <= 0f) throw new ArgumentOutOfRangeException(nameof(powerMultiplier)); // 유효한 공격 배율 확인
            var (attack, protection) = damageType switch // 공격력과 보정 스탯 선택
            { // 유형 비교 시작
                SkillDamageType.Physical => (enemy.PhysicalAttack, defender.Defense), // 물리 공격력과 방어력
                SkillDamageType.Magic => (enemy.MagicAttack, defender.Resistance), // 마법 공격력과 저항력
                _ => throw new ArgumentOutOfRangeException(nameof(damageType)) // 지원하지 않는 공격 유형
            }; // 유형 비교 끝
            var damage = BattleVitals.AfterDefense(attack * (decimal)powerMultiplier, protection); // 실제 피격과 같은 방어 보정
            return Math.Max(1m, damage); // 명중하는 공격의 최소 피해
        } // 피해 예고 끝
    } // 피해 계산 끝
} // 전투 예고 끝

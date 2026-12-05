using System; // 스킬 목록의 읽기 전용 래퍼
using System.Collections.Generic; // 화면에서 읽을 스킬 목록 형식
using ProjectP.Data; // 능력치·공격 유형·공격 범위

namespace ProjectP.Gameplay.Battle // 무지개 보석 스킬 영역
{ // 스킬 정의 시작
    public sealed class RainbowGemSkill // 스킬 이름과 설명 및 고정 효과
    { // 개별 스킬 정의 시작
        private readonly SkillTargetType target; // 선택한 적 또는 모든 적 범위
        private readonly SkillDamageType damageType; // 적용할 공격과 방어 유형
        private readonly decimal damageScale; // 메인 공격력의 기본 피해 배율
        private readonly decimal healingScale; // 메인 최대 체력의 회복 비율
        private readonly decimal shieldScale; // 메인 최대 체력의 보호막 비율
        private readonly decimal periodicScale; // 메인 공격력의 지속 피해 배율
        private readonly int periodicTurns; // 지속 피해 발동 횟수
        private readonly bool cleanse; // 가장 오래된 해로운 효과 해제 여부

        internal RainbowGemSkill(string name, string description, SkillTargetType target, SkillDamageType damageType, decimal damageScale, // 화면 표시 정보와 직접 피해 설정
            decimal healingScale = 0m, decimal shieldScale = 0m, decimal periodicScale = 0m, int periodicTurns = 0, bool cleanse = false) // 추가 효과 설정
        { // 무지개 스킬 값 복사 시작
            Name = name; // 목록과 선택 상태에 표시할 이름
            Description = description; // 실제 공격 범위와 부가 효과 설명
            this.target = target; // 피해 대상 범위 저장
            this.damageType = damageType; // 물리·마법 유형 저장
            this.damageScale = damageScale; // 직접 피해 배율 저장
            this.healingScale = healingScale; // 회복 비율 저장
            this.shieldScale = shieldScale; // 보호막 비율 저장
            this.periodicScale = periodicScale; // 지속 피해 배율 저장
            this.periodicTurns = periodicTurns; // 지속 피해 기간 저장
            this.cleanse = cleanse; // 해로운 효과 해제 설정 저장
        } // 무지개 스킬 값 복사 끝

        public string Name { get; } // 화면에 표시할 읽기 전용 이름
        public string Description { get; } // 효과의 읽기 전용 설명

        internal void ApplyTo(BattleEncounter battle, CharacterStats stats) // 메인 능력치로 현재 조우에 스킬 적용
        { // 무지개 효과 적용 시작
            var originalTarget = battle.TargetIndex; // 직접 피해 적용 전의 선택 대상
            var attack = BattleVitals.ScaledAttack(stats, damageType, battle.Player.AttackMultiplier); // 공격 상태를 반영한 메인 공격력
            if (!battle.ApplySkillDamage(target, damageType, attack * damageScale)) return; // 동일한 전투 피해와 방어 처리
            if (periodicTurns > 0 && battle.IsEnemyAlive(originalTarget)) // 직접 공격을 맞고 살아남은 원래 대상 확인
            { // 지속 피해 적용 시작
                battle.ApplyEnemyStatus(originalTarget, BattleStatusKind.DamageOverTime, attack * periodicScale, periodicTurns); // 원래 대상에게만 다음 턴 피해 부여
            } // 지속 피해 적용 끝
            if (healingScale > 0m) battle.HealPlayer(stats.MaxHp * healingScale); // 편성 보너스를 반영한 메인 회복
            if (shieldScale > 0m) battle.Player.AddShield(stats.MaxHp * shieldScale); // 메인 최대 체력 기준의 보호막
            if (cleanse) battle.Player.CleanseOldestHarmful(); // 가장 먼저 적용된 해로운 효과 하나 해제
        } // 무지개 효과 적용 끝
    } // 개별 스킬 정의 끝

    public static class RainbowGemSkills // 종류별 무지개 보석 스킬 목록
    { // 스킬 목록 시작
        public static IReadOnlyList<RainbowGemSkill> ClickSkills { get; } = Array.AsReadOnly(new RainbowGemSkill[] // 한 보석 클릭 스킬 다섯 개
        { // 클릭 스킬 목록 시작
            new("섬광 베기", "선택한 적에게 강한 물리 피해", SkillTargetType.SelectedEnemy, SkillDamageType.Physical, 2.00m), // 단일 물리 피해
            new("잔광 탄환", "선택한 적에게 마법 피해와 1턴 지속 피해", SkillTargetType.SelectedEnemy, SkillDamageType.Magic, 1.35m, periodicScale: 0.55m, periodicTurns: 1), // 지연 추가 피해
            new("빛의 파동", "모든 적에게 마법 피해", SkillTargetType.AllEnemies, SkillDamageType.Magic, 1.10m), // 전체 마법 피해
            new("생명 흡수", "선택한 적에게 마법 피해 · 최대 체력의 8% 회복", SkillTargetType.SelectedEnemy, SkillDamageType.Magic, 1.15m, healingScale: 0.08m), // 단일 피해와 회복
            new("수호의 강타", "선택한 적에게 물리 피해 · 최대 체력의 12% 보호막", SkillTargetType.SelectedEnemy, SkillDamageType.Physical, 1.15m, shieldScale: 0.12m) // 단일 피해와 보호막
        }); // 클릭 스킬 목록 끝

        public static IReadOnlyList<RainbowGemSkill> UltimateSkills { get; } = Array.AsReadOnly(new RainbowGemSkill[] // 세 보석 연결 궁극기 다섯 개
        { // 궁극기 목록 시작
            new("태양 가르기", "선택한 적에게 매우 강한 물리 피해", SkillTargetType.SelectedEnemy, SkillDamageType.Physical, 5.10m), // 높은 단일 물리 피해
            new("별빛 폭발", "선택한 적에게 강한 마법 피해와 2턴 지속 피해", SkillTargetType.SelectedEnemy, SkillDamageType.Magic, 3.25m, periodicScale: 1.20m, periodicTurns: 2), // 단일 마법과 두 턴 추가 피해
            new("무지개 폭풍", "모든 적에게 강한 마법 피해", SkillTargetType.AllEnemies, SkillDamageType.Magic, 2.70m), // 높은 전체 마법 피해
            new("재생의 물결", "전체 마법 피해 · 최대 HP 28% 회복 · 디버프 1개 해제", SkillTargetType.AllEnemies, SkillDamageType.Magic, 1.80m, healingScale: 0.28m, cleanse: true), // 카드 폭에 맞춘 전체 피해와 회복·해제 설명
            new("광휘의 요새", "모든 적에게 물리 피해 · 최대 체력의 36% 보호막", SkillTargetType.AllEnemies, SkillDamageType.Physical, 1.80m, shieldScale: 0.36m) // 전체 피해와 강화 보호막
        }); // 궁극기 목록 끝
    } // 스킬 목록 끝
} // 스킬 정의 끝

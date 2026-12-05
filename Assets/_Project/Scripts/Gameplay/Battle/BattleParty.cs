using System; // 능력치 보정과 스킬 레벨 검사
using System.Linq; // 캐릭터의 선택한 대표 스킬 검색
using ProjectP.Data; // 편성 값 사본과 스킬 에셋
using ProjectP.Gameplay.Puzzle; // 보드 스킬 적용과 입력 상태

namespace ProjectP.Gameplay.Battle // 전투 파티 영역
{ // 전투 파티 영역 시작
    public sealed class BattleParty // 확정 편성의 스킬과 패시브 상태
    { // 전투 파티 시작
        private readonly SkillData[] skills = new SkillData[1 + PartyFormation.PassiveSlotCount]; // 메인과 패시브 순서의 대표 스킬
        private readonly CharacterStats[] casterStats = new CharacterStats[1 + PartyFormation.PassiveSlotCount]; // 캐릭터별 스킬 효과 계산 기준
        private readonly decimal[] skillScales = new decimal[1 + PartyFormation.PassiveSlotCount]; // 슬롯별 강화 배율
        private readonly int[] cooldowns = new int[1 + PartyFormation.PassiveSlotCount]; // 각 스킬의 남은 쿨타임
        private readonly decimal[] passiveTotals = new decimal[(int)PassiveEffectKind.ActionPoints + 1]; // 같은 효과의 편성 수치 합계
        private bool usedThisTurn; // 이번 턴에 파티 대표 스킬 사용 여부

        public BattleParty(GameDatabase database, PartySnapshot snapshot) // 에셋과 스테이지 편성 사본으로 전투 스킬 구성
        { // 파티 계산 시작
            if (snapshot?.main == null || snapshot.passives?.Count != PartyFormation.PassiveSlotCount) throw new ArgumentException("전투에는 메인 1명과 패시브 3명이 필요합니다.", nameof(snapshot)); // 편성 슬롯 범위 확인
            ReadSlot(database, snapshot.main, 0); // 메인 대표 스킬 구성
            for (var i = 0; i < snapshot.passives.Count; i++) ReadSlot(database, snapshot.passives[i], i + 1); // 패시브 슬롯과 고유 효과 읽기
            var main = casterStats[0]; // 패시브 적용 전의 메인 능력치
            casterStats[0] = new CharacterStats( // 같은 능력치 비율을 합산한 메인 전투 능력치
                WithBonus(main.MaxHp, PassiveEffectKind.MaxHpPercent), // 편성 최대 체력 보정
                WithBonus(main.PhysicalAttack, PassiveEffectKind.PhysicalAttackPercent), // 편성 물리 공격력 보정
                WithBonus(main.MagicAttack, PassiveEffectKind.MagicAttackPercent), // 편성 마법 공격력 보정
                WithBonus(main.Defense, PassiveEffectKind.DefensePercent), // 편성 방어력 보정
                WithBonus(main.Resistance, PassiveEffectKind.ResistancePercent)); // 편성 저항력 보정
        } // 파티 계산 끝

        public int Count => skills.Length; // 사용할 대표 스킬 슬롯 수
        public CharacterStats MainStats => casterStats[0]; // 편성 패시브가 반영된 메인 스탯
        public decimal RecoveryMultiplier => 1m + passiveTotals[(int)PassiveEffectKind.RecoveryPercent]; // 편성 회복 보너스 합산 비율
        public SkillData SkillAt(int slot) => skills[slot]; // 대표 스킬의 종류와 이름
        public int RemainingTurns(int slot) => cooldowns[slot]; // 화면에 쓰는 스킬별 쿨타임

        internal void BoostMainSkill(int percent) => skillScales[0] *= 1m + percent / 100m; // 이번 시도의 메인 스킬 효과 보너스

        internal void AdjustDebugCooldowns(int change) // 검증용 파티 쿨타임 조정
        { // 파티 쿨타임 조정 시작
            for (var i = 0; i < cooldowns.Length; i++) cooldowns[i] = Math.Max(0, cooldowns[i] + change); // 네 슬롯의 현재 쿨타임 변경
        } // 파티 쿨타임 조정 끝

        public static decimal EnhancementMultiplier(int level) // 강화 레벨의 공통 효과 배율
        { // 강화 비율 계산 시작
            if (level < 1 || level > SkillData.MaxEnhanceLevel) throw new ArgumentOutOfRangeException(nameof(level)); // 레벨 범위 확인
            return 1m + (level - 1) * 0.1m; // 레벨 1의 100%와 단계별 10% 증가
        } // 강화 비율 계산 끝

        public void OnPlayerTurnStart(TurnStartStep step) // 턴 시작 처리 중 스킬 상태 갱신
        { // 쿨타임 처리 시작
            if (step != TurnStartStep.TickCooldowns) return; // 정확한 시작 단계에서만 호출
            usedThisTurn = false; // 이번 턴의 파티 스킬 한 번 허용
            for (var i = 0; i < cooldowns.Length; i++) cooldowns[i] = Math.Max(0, cooldowns[i] - 1); // 네 슬롯의 남은 턴 차감
        } // 쿨타임 처리 끝

        public void ApplyOpeningPassives(BattleEncounter battle, PuzzleManager puzzle) // 첫 턴 피버와 입력 전에 편성 시작 효과 적용
        { // 전투 시작 패시브 적용 시작
            battle.Player.AddShield(passiveTotals[(int)PassiveEffectKind.Shield]); // 편성 시작 보호막 합산
            puzzle.ReserveActionPoints(Whole(passiveTotals[(int)PassiveEffectKind.ActionPoints])); // 첫 턴 시작 전에 행동력 지급
        } // 전투 시작 패시브 적용 끝

        public bool CanUse(int slot, BattleEncounter battle, bool hasConnection) // 쿨타임과 입력 상태를 검사한 스킬 가용성
        { // 스킬 가능 조건 시작
            return slot >= 0 && slot < Count && battle?.Turns.Phase == BattleTurnPhase.PlayerInput // 유효 슬롯과 조작 가능 턴 확인
                && battle.CanContinue && !hasConnection && !usedThisTurn && cooldowns[slot] == 0; // 보석을 잇기 전 파티 공통 1회 제한 확인
        } // 스킬 가능 조건 끝

        public bool TryUse(int slot, BattleEncounter battle, PuzzleManager puzzle = null) // 선택한 스킬을 실제 전투와 보드에 적용
        { // 스킬 사용 시작
            if (!CanUse(slot, battle, puzzle != null && puzzle.Connection.Count > 0)) return false; // 연결과 사용 제한 확인
            var data = skills[slot]; // 스킬 설정 조회
            var scale = skillScales[slot]; // 슬롯의 강화 레벨 배율
            var stats = casterStats[slot]; // 해당 스킬 사용자의 능력치
            var power = (decimal)data.PowerMultiplier * scale; // 레벨이 반영된 효과 계수
            var applied = data.EffectKind switch // 스킬 데이터에 따른 주효과 적용
            { // 주효과 비교 시작
                SkillEffectKind.Damage => ApplyDamage(battle, slot, data, stats, power), // 선택한 대상 또는 전체 피해
                SkillEffectKind.Heal => ApplyHeal(battle, stats.MaxHp * power), // 사용자의 최대 체력을 기준으로 메인 회복
                SkillEffectKind.Shield => ApplyStatus(battle, SkillStatusEffect.Shield, stats.MaxHp, power, data.StatusTurns), // 메인 수치형 보호막
                SkillEffectKind.GrantStatus => ApplyStatus(battle, data.StatusEffect, stats.MaxHp, power, data.StatusTurns), // 방어·저항 증가 상태 효과
                SkillEffectKind.GrantActionPoints => puzzle != null && puzzle.ReserveActionPoints(Whole(data.FixedAmount * scale)), // 다음 턴 행동력 보너스
                SkillEffectKind.CreateGems or SkillEffectKind.ConvertGems or SkillEffectKind.RandomizeGems => puzzle != null // 실제 보드가 준비돼 있는지 확인
                    && puzzle.TryChangeGems(data.EffectKind, Whole(data.GemCount * scale), data.SourceGem, data.ResultGem), // 지정 생성·종류 변환·무작위 변경
                _ => false // 실행할 수 없는 스킬 효과
            }; // 주효과 비교 끝
            if (!applied) return false; // 대상이 없는 보드 효과에 사용 기회 보존
            if (data.StatusEffect != SkillStatusEffect.None && data.EffectKind != SkillEffectKind.GrantStatus // 아래에서 처리할 별도 추가 상태 확인
                && !(data.EffectKind == SkillEffectKind.Shield && data.StatusEffect == SkillStatusEffect.Shield)) // 보호막 중복 적용 방지
            { // 추가 상태 효과 시작
                ApplyStatus(battle, data.StatusEffect, stats.MaxHp, power, data.StatusTurns); // 데이터에 지정한 추가 상태 효과 적용
            } // 추가 상태 효과 끝

            usedThisTurn = true; // 다른 대표 스킬도 이번 턴에 잠금
            cooldowns[slot] = data.Cooldown; // 해당 스킬의 고유 쿨타임 시작
            battle.FinishImmediateEffects(); // 효과 확정과 마지막 적 처치 검사
            if (battle.HasWon && puzzle != null) puzzle.LockTurnInput(); // 승리 시 보석으로 턴을 진행하지 않음
            return true; // 스킬 사용 확정
        } // 스킬 사용 끝

        private void ReadSlot(GameDatabase database, CharacterSnapshot snapshot, int slot) // 실제 보유 스킬과 캐릭터 값으로 슬롯 구성
        { // 슬롯 데이터 조회 시작
            var character = database.GetCharacter(snapshot.characterId); // 편성한 캐릭터 에셋
            skills[slot] = character?.Skills.FirstOrDefault(skill => skill != null && skill.Id == snapshot.skillId) // 같은 캐릭터가 보유한 대표 스킬 조회
                ?? throw new ArgumentException($"대표 스킬이 등록되지 않았습니다. {snapshot.skillId}", nameof(snapshot)); // 누락된 스킬 진입 오류
            casterStats[slot] = new CharacterStats(snapshot.maxHp, snapshot.physicalAttack, snapshot.magicAttack, snapshot.defense, snapshot.resistance); // 편성 시점의 능력치
            skillScales[slot] = EnhancementMultiplier(Math.Max(1, snapshot.skillLevel)); // 구 버전의 미지정 레벨은 1로 복원
            var passive = character.Passive; // 캐릭터 고유 패시브 에셋
            if (slot == 0 || passive == null || passive.Id != snapshot.passiveId) return; // 세 패시브 슬롯에서만 고유 효과 사용
            var startingEffect = passive.EffectKind == PassiveEffectKind.Shield || passive.EffectKind == PassiveEffectKind.ActionPoints; // 첫 턴 발동용 효과 구분
            if (startingEffect == (passive.Trigger == PassiveTrigger.BattleStart)) passiveTotals[(int)passive.EffectKind] += (decimal)passive.Amount; // 조건이 일치하는 동일 효과 합산
        } // 슬롯 데이터 조회 끝

        private int WithBonus(int amount, PassiveEffectKind kind) => Whole(amount * (1m + passiveTotals[(int)kind])); // 합산한 비율을 적용한 뒤 능력치 확정

        private static int Whole(decimal amount) => (int)Math.Floor(amount); // 소수점 수치를 정수 슬롯 개수로 변환

        private static bool ApplyDamage(BattleEncounter battle, int slot, SkillData data, CharacterStats stats, decimal power) // 스킬 사용자의 공격력으로 피해 계산
        { // 대표 공격 적용 시작
            var bonus = slot == 0 ? battle.Player.AttackMultiplier : 1m; // 메인에게 걸린 공격력 상태 효과
            var amount = BattleVitals.ScaledAttack(stats, data.DamageType, power * bonus); // 타입에 맞는 사용자의 공격력과 계수
            return battle.ApplySkillDamage(data.TargetType, data.DamageType, amount); // 방어를 포함한 공통 적 피해 계산에 적용
        } // 대표 공격 적용 끝

        private static bool ApplyHeal(BattleEncounter battle, decimal amount) // 사용자 스탯으로 메인 체력 회복
        { // 대표 회복 적용 시작
            battle.HealPlayer(amount); // 편성 회복 보너스를 공통 적용
            return true; // 대상이 있는 유효한 회복 스킬 사용
        } // 대표 회복 적용 끝

        private static bool ApplyStatus(BattleEncounter battle, SkillStatusEffect effect, int casterMaxHp, decimal power, int turns) // 메인에게 수치형 보호막 또는 상태 부여
        { // 보호 스킬 처리 시작
            switch (effect) // 데이터에 설정된 보호 효과 확인
            { // 보호 효과 비교 시작
                case SkillStatusEffect.Shield: // 수치형 보호막 부여
                    battle.Player.AddShield(casterMaxHp * power); // 스킬 사용자 최대 체력에 계수 적용
                    return true; // 보호막 적용 완료
                case SkillStatusEffect.DefenseUp: // 물리 방어력 증가
                    battle.Player.ApplyStatus(BattleStatusKind.DefenseModifier, power, turns); // 중첩 없이 지속 상태 발동
                    return true; // 방어력 상태 적용 완료
                case SkillStatusEffect.ResistanceUp: // 마법 저항력 증가
                    battle.Player.ApplyStatus(BattleStatusKind.ResistanceModifier, power, turns); // 중첩 없이 지속 상태 발동
                    return true; // 저항력 상태 적용 완료
                default: // 지원하지 않거나 비어 있는 설정
                    return false; // 효과 발동 없음
            } // 보호 효과 비교 끝
        } // 보호 스킬 처리 끝
    } // 전투 파티 끝
} // 전투 파티 영역 끝

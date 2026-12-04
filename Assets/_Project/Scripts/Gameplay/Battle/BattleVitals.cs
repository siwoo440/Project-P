using System; // 소수점 계산과 입력 범위 검사
using System.Collections.Generic; // 적용 순서대로 보관할 상태 효과
using ProjectP.Data; // 방어 능력치와 피해 유형

namespace ProjectP.Gameplay.Battle // 전투 수치 영역
{ // 전투 수치 영역 시작
    public enum BattleStatusKind // 지속 턴이 있는 일반 상태 효과
    { // 상태 효과 시작
        AttackModifier, // 물리·마법 공격력 비율 변화
        DefenseModifier, // 물리 방어력 비율 변화
        ResistanceModifier, // 마법 저항력 비율 변화
        DamageReduction, // 받는 피해 감소 비율
        DamageOverTime // 매 플레이어 턴 시작 시 피해
    } // 상태 효과 끝

    public sealed class BattleVitals // 전투원 한 명의 체력·보호막·상태 효과
    { // 생명 상태 시작
        private readonly List<Status> statuses = new List<Status>(); // 최근 적용 순서를 유지하는 상태 목록
        private readonly CharacterStats stats; // 보호막 상한과 방어 계산 능력치

        public BattleVitals(CharacterStats stats, decimal? startingHp = null) // 진입 체력과 방어 능력치 초기화
        { // 전투원 초기화 시작
            if (stats.MaxHp < 1) throw new ArgumentOutOfRangeException(nameof(stats)); // 최대 체력 양수 확인
            this.stats = stats; // 원본 능력치 값 복사
            Hp = Math.Clamp(startingHp ?? stats.MaxHp, 0m, stats.MaxHp); // 진입한 체력으로 시작하고 누락 시 최대 체력 사용
        } // 전투원 초기화 끝

        public decimal Hp { get; private set; } // 묶음 처리 중 소수점을 유지하는 체력
        public decimal Shield { get; private set; } // 이번 턴 획득한 남은 보호막
        public int MaxHp => stats.MaxHp; // 원본 최대 체력
        public bool IsAlive => Hp > 0m; // 양수 체력이면 생존
        public decimal AttackMultiplier => Math.Max(0m, 1m + Amount(BattleStatusKind.AttackModifier)); // 공격 스탯 공통 비율

        public decimal TakeDamage(decimal amount, SkillDamageType type = SkillDamageType.None) // 최종 피해를 보호막과 체력에 적용
        { // 받는 피해 적용 시작
            if (!IsAlive || amount <= 0m) return 0m; // 사망한 대상과 비양수 피해 생략
            var guard = type switch // 피해 유형에 맞는 방어 능력치
            { // 방어 수치 선택 시작
                SkillDamageType.Physical => stats.Defense * (1m + Amount(BattleStatusKind.DefenseModifier)), // 물리 방어력과 상태 변화
                SkillDamageType.Magic => stats.Resistance * (1m + Amount(BattleStatusKind.ResistanceModifier)), // 마법 저항력과 상태 변화
                _ => 0m // 고정 지속 피해에는 유형별 방어 없음
            }; // 방어 수치 선택 끝
            var damage = AfterDefense(amount, guard) * (1m - Math.Min(1m, Amount(BattleStatusKind.DamageReduction))); // 방어·저항 다음 피해 감소 적용
            var absorbed = Math.Min(Shield, damage); // 현재 보호막에서 먼저 흡수
            Shield -= absorbed; // 사용한 보호막 차감
            damage -= absorbed; // 보호막을 통과한 피해
            if (damage <= 0m) return 0m; // 완전히 흡수되면 체력 피해 없음
            var lost = Math.Min(Hp, Math.Max(1m, damage)); // 최소 피해와 실제 체력 손실 범위
            Hp -= lost; // 체력이 0이면 즉시 쓰러짐
            return lost; // 실제로 줄어든 체력
        } // 받는 피해 적용 끝

        internal static decimal AfterDefense(decimal amount, decimal guard) => amount * 100m / (100m + Math.Max(0m, guard)); // 적 예고와 공통인 방어 보정

        internal static decimal ScaledAttack(CharacterStats attacker, SkillDamageType type, decimal multiplier) // 공격 유형과 배율의 공통 피해 계산
        { // 공격력 선택 시작
            var attack = type == SkillDamageType.Physical ? attacker.PhysicalAttack : attacker.MagicAttack; // 공격 유형에 해당하는 능력치 선택
            return attack * multiplier; // 방어 이전에 적용하는 개별 공격 배율
        } // 공격력 선택 끝

        public void Heal(decimal amount) // 체력을 최대치까지만 회복
        { // 회복 시작
            if (IsAlive && amount > 0m) Hp = Math.Min(MaxHp, Hp + amount); // 살아 있는 대상의 소수점 회복
        } // 회복 끝

        public void AddShield(decimal amount) // 보호막을 같은 턴 안에서 합산
        { // 보호막 추가 시작
            if (IsAlive && amount > 0m) Shield = Math.Min(MaxHp, Shield + amount); // 최대 체력만큼 보호막 허용
        } // 보호막 추가 끝

        public void ClearShield() => Shield = 0m; // 다음 플레이어 턴의 이전 보호막 제거

        internal void AdjustDebugHealth(int change) => Hp = Math.Clamp(Hp + change, 0m, MaxHp); // 검증용 체력 조정과 최대 체력 제한

        public void Commit(bool finalizeShield = true) // 효과 묶음 적용 이후 수치 확정
        { // 체력·보호막 확정 시작
            if (IsAlive) Hp = Math.Max(1m, Math.Floor(Hp)); // 생존 체력 최소 1과 소수점 버림
            if (finalizeShield) Shield = Math.Floor(Shield); // 같은 턴의 보호막 추가가 끝난 뒤 소수점 버림
        } // 체력·보호막 확정 끝

        public void ApplyStatus(BattleStatusKind kind, decimal amount, int duration) // 일반 효과 적용 또는 지속 시간 갱신
        { // 상태 적용 시작
            if (!IsAlive || duration < 1 || amount == 0m) return; // 사망하거나 의미 없는 새 효과 생략
            if (amount < 0m && (kind == BattleStatusKind.DamageReduction || kind == BattleStatusKind.DamageOverTime)) return; // 피해 효과의 음수 방지
            foreach (var status in statuses) // 같은 종류와 유불리의 기존 상태 검색
            { // 기존 상태 검색 시작
                if (status.Kind != kind || Math.Sign(status.Amount) != Math.Sign(amount)) continue; // 다른 효과는 동시에 유지
                status.RemainingTurns = duration; // 강도와 적용 순서 유지한 채 시간 갱신
                return; // 같은 효과 중복 등록 방지
            } // 기존 상태 검색 끝

            statuses.Add(new Status(kind, amount, duration)); // 적용 순서 마지막에 새 효과 추가
        } // 상태 적용 끝

        public void ApplyPeriodicDamage() => TakeDamage(Amount(BattleStatusKind.DamageOverTime)); // 매 플레이어 턴 시작의 지속 피해

        public void ExpireStatuses() // 적용한 효과들의 잔여 턴 차감
        { // 상태 만료 시작
            for (var i = statuses.Count - 1; i >= 0; i--) // 삭제 시 나머지 순서 유지를 위한 끝부터 순회
            { // 개별 상태 만료 시작
                if (--statuses[i].RemainingTurns == 0) statuses.RemoveAt(i); // 마지막 턴을 끝낸 상태 정리
            } // 개별 상태 만료 끝
        } // 상태 만료 끝

        public bool CleanseOldestHarmful() // 가장 먼저 적용한 해로운 효과 한 개 해제
        { // 일반 해제 시작
            var index = statuses.FindIndex(status => status.Kind == BattleStatusKind.DamageOverTime || status.Amount < 0m); // 보호막과 유리한 효과를 제외한 첫 인덱스
            if (index < 0) return false; // 제거할 해로운 효과 없음
            statuses.RemoveAt(index); // 나머지 적용 순서를 보존하며 제거
            return true; // 해제 성공
        } // 일반 해제 끝

        private decimal Amount(BattleStatusKind kind) // 일치하는 상태 변화량 조회
        { // 상태 수치 조회 시작
            var amount = 0m; // 상태가 없을 때 수치 변화 없음
            foreach (var status in statuses) // 부호가 다른 효과까지 조회
            { // 같은 능력치의 증가·감소 상태 검사
                if (status.Kind == kind) amount += status.Amount; // 서로 다른 유리·해로운 상태 합산
            } // 상태 목록 조회 끝

            return amount; // 현재 상태에 따른 능력치 변화량
        } // 상태 수치 조회 끝

        private sealed class Status // 상태 효과 한 개의 세부 값
        { // 상태 데이터 시작
            public Status(BattleStatusKind kind, decimal amount, int duration) // 최초 적용 수치와 기간 보관
            { // 개별 상태 설정 시작
                Kind = kind; // 효과의 종류
                Amount = amount; // 최초 수치
                RemainingTurns = duration; // 남은 효과 턴
            } // 개별 상태 설정 끝

            public BattleStatusKind Kind { get; } // 효과 종류
            public decimal Amount { get; } // 적용 시 최초 수치
            public int RemainingTurns { get; set; } // 갱신 또는 차감될 잔여 턴
        } // 상태 데이터 끝
    } // 생명 상태 끝
} // 전투 수치 영역 끝

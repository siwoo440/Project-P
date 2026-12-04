using System; // 전투 시작값 검증과 대상 변경용 난수
using System.Collections.Generic; // 배치된 적 목록
using ProjectP.Data; // 전투원 유형별 방어 능력치
using ProjectP.Gameplay.Puzzle; // 보석 경로의 순차 효과와 지연 상한

namespace ProjectP.Gameplay.Battle // 전투 실행 데이터 영역
{ // 전투 데이터 시작
    public readonly struct BattleEnemySeed // 적 한 마리의 초기 전투 상태
    { // 적 시작 데이터 시작
        public BattleEnemySeed(int maxHp, int actionCount, int patternLength) : this(new CharacterStats(maxHp, 0, 0, 0, 0), actionCount, patternLength) // 방어 없는 검증용 적 설정
        { // 기본 능력치로 생성 시작
        } // 기본 능력치로 생성 끝

        public BattleEnemySeed(CharacterStats stats, int actionCount, int patternLength) // 적의 실제 능력치와 행동 설정
        { // 시작값 구성 시작
            Stats = stats; // 능력치 복사
            ActionCount = actionCount; // 기본 행동 간격 복사
            PatternLength = patternLength; // 고정 행동 패턴 길이 복사
        } // 시작값 구성 끝

        public CharacterStats Stats { get; } // HP와 방어·저항의 전투 시작 값
        public int ActionCount { get; } // 적 기본 행동 카운트
        public int PatternLength { get; } // 고정 행동 순서 길이
    } // 적 시작 데이터 끝

    public sealed class BattleEncounter // 한 전투의 체력과 적 행동 및 공격 대상 상태
    { // 전투 상태 시작
        public const int MaxEnemyCount = 5; // 최대 동시 전투 적 수
        private readonly BattleVitals[] enemyVitals; // 적별 체력·보호막·상태 효과
        private readonly EnemyActionState[] enemyActions; // 적마다 독립적인 행동 상태
        private readonly TargetSelection targets; // 생존 적과 현재 대상
        private readonly int maxGemDelay; // 한 턴에 같은 적에게 적용 가능한 지연
        private readonly decimal recoveryMultiplier; // 편성 패시브의 회복량 비율

        public BattleEncounter(int playerMaxHp, IReadOnlyList<BattleEnemySeed> enemies, int maxGemDelay, Random random) // 방어 없는 기본 검증용 메인
            : this(new CharacterStats(playerMaxHp, 0, 0, 0, 0), enemies, maxGemDelay, random) // 전투원 능력치 생성 위임
        { // 기본 전투 초기화 시작
        } // 기본 전투 초기화 끝

        public BattleEncounter(CharacterStats playerStats, IReadOnlyList<BattleEnemySeed> enemies, int maxGemDelay, Random random, decimal recoveryMultiplier = 1m) // 메인 능력치와 적 배치로 전투 준비
        { // 전투 초기화 시작
            if (enemies == null || enemies.Count < 1 || enemies.Count > MaxEnemyCount) throw new ArgumentOutOfRangeException(nameof(enemies)); // 전투 적 수 범위 확인
            if (maxGemDelay < 0) throw new ArgumentOutOfRangeException(nameof(maxGemDelay)); // 지연 한도 확인
            Player = new BattleVitals(playerStats); // 메인 체력과 보호 상태 초기화
            this.maxGemDelay = maxGemDelay; // 적별 지연 한도 저장
            this.recoveryMultiplier = Math.Max(0m, recoveryMultiplier); // 편성에서 합산한 회복 비율 보관
            targets = new TargetSelection(enemies.Count, random); // 왼쪽 첫 적과 난수 기반 대상 변경
            enemyVitals = new BattleVitals[enemies.Count]; // 적별 생명 상태 배열
            enemyActions = new EnemyActionState[enemies.Count]; // 적별 행동 상태 배열
            for (var i = 0; i < enemies.Count; i++) // 배치 순서대로 각 적 초기화
            { // 개별 적 구성 시작
                var enemy = enemies[i]; // 시작값 조회
                enemyVitals[i] = new BattleVitals(enemy.Stats); // 시작 체력과 방어 능력치 복사
                enemyActions[i] = new EnemyActionState(enemy.ActionCount, enemy.PatternLength); // 행동 간격과 순서 초기화
            } // 개별 적 구성 끝
        } // 전투 초기화 끝

        public TurnManager Turns { get; } = new TurnManager(); // 전투 턴 진행 상태
        public BattleVitals Player { get; } // 메인 캐릭터의 체력·보호막·상태
        public int PlayerMaxHp => Player.MaxHp; // 메인 캐릭터 최대 체력
        public decimal PlayerHp => Player.Hp; // 메인 캐릭터 현재 체력
        public int TargetIndex => targets.Current; // 현재 대상 순번과 전멸 시 -1
        public int EnemyCount => enemyVitals.Length; // 배치한 적 수
        public bool CanContinue => Player.IsAlive && targets.HasTarget; // 양쪽 모두 생존 여부
        public bool HasWon => Turns.Phase == BattleTurnPhase.Ended && Player.IsAlive && !targets.HasTarget; // 적 전멸로 확정된 승리

        public decimal EnemyHp(int index) => enemyVitals[index].Hp; // 순번에 해당하는 적의 체력
        public EnemyActionState EnemyAction(int index) => enemyActions[index]; // 순번에 해당하는 적의 행동 상태
        public bool IsEnemyAlive(int index) => targets.IsAlive(index); // 적의 생존 여부

        public bool StartPlayerTurn(Action<TurnStartStep> apply = null) // 양쪽 전투원의 상태와 보호막을 처리한 뒤 입력 허용
        { // 실제 턴 열기 시작
            return Turns.StartPlayerTurn(step => // 전투 상태와 화면에 턴 시작 처리를 연결
            { // 시작 단계 실행 시작
                ApplyTurnStartStep(step); // 전투원 체력 및 상태 처리
                apply?.Invoke(step); // 보드 입력 등 호출부의 추가 처리
            }, () => CanContinue); // 상태 발동 이후 승패 상태 확인
        } // 실제 턴 열기 끝

        public bool TrySelectTarget(int index) => Turns.Phase == BattleTurnPhase.PlayerInput && targets.Select(index); // 플레이어 입력 중에만 생존 적 선택

        public void ApplyPlayerDamage(decimal amount, SkillDamageType type = SkillDamageType.None) => Player.TakeDamage(amount, type); // 메인 방어와 보호막을 적용한 피해

        public void HealPlayer(decimal amount) => Player.Heal(amount * recoveryMultiplier); // 모든 회복에 공통 편성 보너스 적용

        public void ApplyEnemyStatus(int index, BattleStatusKind kind, decimal amount, int duration) => enemyVitals[index].ApplyStatus(kind, amount, duration); // 지정한 적에게 지속 효과 적용

        public void ApplyGemEffects(EffectSummary summary) // 경로의 효과를 앞 보석부터 순차 적용
        { // 경로 효과 적용 시작
            if (Turns.Phase != BattleTurnPhase.ResolvingPlayer) return; // 확정된 경로에서만 효과 적용
            var delay = new GemDelayBudget(maxGemDelay); // 이 경로의 적별 공통 지연 한도
            foreach (var effect in summary.Events) // 보석 연결과 연속 강화의 순서 유지
            { // 경로 효과 분기 시작
                if (effect.Kind == GemEffectKind.Heal) // 메인 캐릭터 회복 여부
                { // 회복 효과 시작
                    HealPlayer(effect.Amount); // 적이 모두 쓰러진 뒤의 회복도 적용
                    continue; // 회복 대상은 메인 캐릭터 고정
                } // 회복 효과 끝
                if (effect.Kind != GemEffectKind.PhysicalDamage && effect.Kind != GemEffectKind.MagicDamage && effect.Kind != GemEffectKind.Delay) continue; // 전투 대상이 있는 효과만 처리
                if (effect.Target == EffectTarget.Single) // 현재 대상 하나에 적용
                { // 단일 대상 적용 시작
                    if (targets.HasTarget) ApplyEnemyEffect(TargetIndex, effect, delay); // 매 효과 직전의 생존 대상으로 전달
                    continue; // 단일 대상 처리 종료
                } // 단일 대상 적용 끝

                for (var i = 0; i < EnemyCount; i++) // 화면 왼쪽에서 오른쪽으로 전체 대상 순회
                { // 전체 대상 효과 산정 시작
                    if (IsEnemyAlive(i)) ApplyEnemyEffect(i, effect, delay); // 이미 죽은 적 생략
                } // 전체 대상 효과 산정 끝
            } // 경로 효과 분기 끝
        } // 경로 효과 적용 끝

        internal bool ApplySkillDamage(SkillTargetType target, SkillDamageType type, decimal amount) // 대표 스킬의 단일·전체 피해
        { // 스킬 공격 시작
            if (!targets.HasTarget || type == SkillDamageType.None) return false; // 공격 대상과 피해 유형 검사
            if (target == SkillTargetType.SelectedEnemy) // 현재 선택한 적에게만 공격
            { // 단일 스킬 시작
                DamageEnemy(TargetIndex, type, amount); // 선택한 대상의 상태와 방어 적용
                return true; // 단일 피해 적용
            } // 단일 스킬 끝

            if (target != SkillTargetType.AllEnemies) return false; // 보드 또는 메인 대상에서 공격 생략
            for (var i = 0; i < EnemyCount; i++) // 전체 공격은 살아 있는 적 순회
            { // 전체 스킬 피해 시작
                if (IsEnemyAlive(i)) DamageEnemy(i, type, amount); // 살아 있는 적마다 피해 적용
            } // 전체 스킬 피해 끝

            return true; // 전체 피해 적용
        } // 스킬 공격 끝

        internal void FinishSkillEffects() // 대표 스킬 효과를 즉시 확정
        { // 스킬 효과 완료 시작
            var canContinue = CanContinue; // 보석 입력이 뒤따르는지 확인
            CommitVitals(finalizeShield: !canContinue); // 계속되는 턴의 보호막은 같은 턴 추가 획득에 대비해 보존
            if (!canContinue) Turns.EndAfterSkill(); // 마지막 적 처치 후 즉시 승리
        } // 스킬 효과 완료 끝

        public bool FinishPlayerAction() // 보석 낙하·보충 완료 또는 턴 넘기기 처리
        { // 적 차례 준비 시작
            if (Turns.Phase != BattleTurnPhase.ResolvingPlayer) return false; // 중복 완료와 처리 전 완료 차단
            CommitVitals(); // 보드가 정리된 뒤 경로 전체 체력과 보호막 확정
            Turns.FinishPlayerAction(CanContinue); // 확정 체력에 따라 적 단계 또는 종료
            if (Turns.Phase != BattleTurnPhase.Enemy) return true; // 적 전멸이나 메인 처치로 전투 종료
            for (var i = 0; i < EnemyCount; i++) // 배치 순서대로 적 준비 확인
            { // 다음 행동까지 남은 턴 차감 시작
                if (IsEnemyAlive(i)) enemyActions[i].Tick(); // 살아 있는 적 카운트만 1 감소
            } // 다음 행동까지 남은 턴 차감 끝

            return true; // 플레이어 행동 완료
        } // 적 차례 준비 끝

        public bool FinishEnemyPhase() // 적 행동의 수치 확정과 다음 턴 준비
        { // 적 단계 수치 확정 시작
            if (Turns.Phase != BattleTurnPhase.Enemy) return false; // 적 단계 이외 호출 거부
            CommitVitals(); // 이번 적 행동에 따른 수치 확정
            return Turns.CompleteEnemyPhase(CanContinue); // 생존 여부로 다음 단계 결정
        } // 적 단계 수치 확정 끝

        private void ApplyTurnStartStep(TurnStartStep step) // 기획서 순서의 상태 처리
        { // 턴 시작 효과 적용 시작
            switch (step) // 양쪽 전투원에게 적용할 처리 선택
            { // 시작 처리 단계 비교 시작
                case TurnStartStep.ClearShield: // 첫 단계의 이전 보호막 제거
                    Player.ClearShield(); // 메인 보호막 비우기
                    foreach (var enemy in enemyVitals) enemy.ClearShield(); // 적 보호막 비우기
                    break; // 보호막 제거 완료
                case TurnStartStep.ApplyStatuses: // 행동 카운트와 독립된 지속 효과 발동
                    Player.ApplyPeriodicDamage(); // 메인에게 걸린 지속 피해 발동
                    for (var i = 0; i < EnemyCount; i++) // 살아 있는 적의 상태 적용
                    { // 적별 상태 확인 시작
                        if (!IsEnemyAlive(i)) continue; // 이전에 쓰러진 적 제외
                        enemyVitals[i].ApplyPeriodicDamage(); // 해당 적의 지속 피해 발동
                        UpdateTargetAfterDamage(i); // 피해로 쓰러졌다면 대상 변경
                    } // 적별 상태 확인 끝
                    CommitVitals(); // 양쪽의 상태 피해 이후 체력 확정
                    break; // 상태 효과 발동 완료
                case TurnStartStep.ExpireStatuses: // 승패 확인을 통과한 뒤 상태 차감
                    Player.ExpireStatuses(); // 메인의 상태 지속 턴 차감
                    foreach (var enemy in enemyVitals) // 생존 적의 상태 지속 턴 차감
                    { // 적 상태 만료 검사 시작
                        if (enemy.IsAlive) enemy.ExpireStatuses(); // 살아 있는 적의 만료 상태 제거
                    } // 적 상태 만료 검사 끝
                    break; // 상태 효과 만료 완료
            } // 시작 처리 단계 비교 끝
        } // 턴 시작 효과 적용 끝

        private void CommitVitals(bool finalizeShield = true) // 현재 효과 묶음의 양쪽 수치 확정
        { // 체력과 보호막 확정 시작
            Player.Commit(finalizeShield); // 메인 체력과 보호막 확정
            foreach (var enemy in enemyVitals) enemy.Commit(finalizeShield); // 적별 체력과 보호막 확정
        } // 체력과 보호막 확정 끝

        private void ApplyEnemyEffect(int index, GemEffectEvent effect, GemDelayBudget delay) // 적 한 마리에게 보석 효과 적용
        { // 대상 효과 시작
            if (effect.Kind == GemEffectKind.Delay) // 혼돈 보석의 행동 지연 여부
            { // 지연 처리 시작
                enemyActions[index].Delay(delay.Apply(index, (int)effect.Amount)); // 대상별 상한으로 실제 카운트 증가
                return; // 행동 지연 처리 종료
            } // 지연 처리 끝

            var type = effect.Kind == GemEffectKind.PhysicalDamage ? SkillDamageType.Physical : SkillDamageType.Magic; // 보석 피해에 대응하는 방어 유형
            DamageEnemy(index, type, effect.Amount * Player.AttackMultiplier); // 공격 상태와 적 방어를 순서대로 적용
        } // 대상 효과 끝

        private void DamageEnemy(int index, SkillDamageType type, decimal amount) // 보석과 스킬의 공통 적 피해
        { // 적 피해 적용 시작
            enemyVitals[index].TakeDamage(amount, type); // 대상 방어·보호막이 적용된 피해
            UpdateTargetAfterDamage(index); // 다음 효과가 적용되기 전 대상 확인
        } // 적 피해 적용 끝

        private void UpdateTargetAfterDamage(int index) // 쓰러진 적의 공격 대상 상태 갱신
        { // 공격 대상 갱신 시작
            if (!enemyVitals[index].IsAlive) targets.MarkDefeated(index); // 사망한 적을 선택과 자동 재지정에서 제거
        } // 공격 대상 갱신 끝
    } // 전투 상태 끝
} // 전투 데이터 끝

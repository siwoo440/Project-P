using System; // 전투 시작값 검증과 대상 변경용 난수
using System.Collections.Generic; // 배치된 적 목록
using ProjectP.Data; // 전투원 유형별 방어 능력치
using ProjectP.Gameplay.Puzzle; // 보석 경로의 순차 효과와 지연 상한

namespace ProjectP.Gameplay.Battle // 전투 실행 데이터 영역
{ // 전투 데이터 시작
    public enum BattleOutcome // 현재 전투의 최종 결과
    { // 전투 결과 시작
        InProgress, // 아직 진행 중인 전투
        Victory, // 메인이 생존하고 적 전멸
        Defeat // 메인 체력 0으로 전투 종료
    } // 전투 결과 끝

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
            Definition = null; // 행동 에셋 없는 규칙 테스트 초기값
        } // 시작값 구성 끝

        public BattleEnemySeed(EnemyData data) : this(data.BaseStats, data.BaseActionCount, data.ActionPattern.Count) // 적 에셋에서 런타임 초기값 복사
        { // 적 에셋 초기화 시작
            Definition = data; // 실제 적 단계에서 실행할 행동 패턴
        } // 적 에셋 초기화 끝

        public CharacterStats Stats { get; } // HP와 방어·저항의 전투 시작 값
        public int ActionCount { get; } // 적 기본 행동 카운트
        public int PatternLength { get; } // 고정 행동 순서 길이
        internal EnemyData Definition { get; } // 플레이에서 읽을 개별 행동 원본
    } // 적 시작 데이터 끝

    public sealed class BattleEncounter // 한 전투의 체력과 적 행동 및 공격 대상 상태
    { // 전투 상태 시작
        public const int MaxEnemyCount = 5; // 최대 동시 전투 적 수
        private readonly BattleVitals[] enemyVitals; // 적별 체력·보호막·상태 효과
        private readonly EnemyActionState[] enemyActions; // 적마다 독립적인 행동 상태
        private readonly EnemyData[] enemyDefinitions; // 배치 순서대로 사용할 실제 적 행동 에셋
        private readonly TargetSelection targets; // 생존 적과 현재 대상
        private readonly int maxGemDelay; // 한 턴에 같은 적에게 적용 가능한 지연
        private readonly decimal recoveryMultiplier; // 편성 패시브의 회복량 비율

        public BattleEncounter(int playerMaxHp, IReadOnlyList<BattleEnemySeed> enemies, int maxGemDelay, Random random) // 방어 없는 기본 검증용 메인
            : this(new CharacterStats(playerMaxHp, 0, 0, 0, 0), enemies, maxGemDelay, random) // 전투원 능력치 생성 위임
        { // 기본 전투 초기화 시작
        } // 기본 전투 초기화 끝

        public BattleEncounter(CharacterStats playerStats, IReadOnlyList<BattleEnemySeed> enemies, int maxGemDelay, Random random, decimal recoveryMultiplier = 1m, decimal? initialPlayerHp = null) // 편성과 방 진입 체력으로 전투 준비
        { // 전투 초기화 시작
            if (enemies == null || enemies.Count < 1 || enemies.Count > MaxEnemyCount) throw new ArgumentOutOfRangeException(nameof(enemies)); // 전투 적 수 범위 확인
            if (maxGemDelay < 0) throw new ArgumentOutOfRangeException(nameof(maxGemDelay)); // 지연 한도 확인
            Player = new BattleVitals(playerStats, initialPlayerHp); // 방 진입 당시 메인 체력과 상태 초기화
            this.maxGemDelay = maxGemDelay; // 적별 지연 한도 저장
            this.recoveryMultiplier = Math.Max(0m, recoveryMultiplier); // 편성에서 합산한 회복 비율 보관
            targets = new TargetSelection(enemies.Count, random); // 왼쪽 첫 적과 난수 기반 대상 변경
            enemyVitals = new BattleVitals[enemies.Count]; // 적별 생명 상태 배열
            enemyActions = new EnemyActionState[enemies.Count]; // 적별 행동 상태 배열
            enemyDefinitions = new EnemyData[enemies.Count]; // 적별 개별 행동 에셋 배열
            for (var i = 0; i < enemies.Count; i++) // 배치 순서대로 각 적 초기화
            { // 개별 적 구성 시작
                var enemy = enemies[i]; // 시작값 조회
                enemyVitals[i] = new BattleVitals(enemy.Stats); // 시작 체력과 방어 능력치 복사
                enemyActions[i] = new EnemyActionState(enemy.ActionCount, enemy.PatternLength); // 행동 간격과 순서 초기화
                enemyDefinitions[i] = enemy.Definition; // 지정된 고정 행동 패턴 참조
            } // 개별 적 구성 끝
        } // 전투 초기화 끝

        public TurnManager Turns { get; } = new TurnManager(); // 전투 턴 진행 상태
        public BattleVitals Player { get; } // 메인 캐릭터의 체력·보호막·상태
        public int PlayerMaxHp => Player.MaxHp; // 메인 캐릭터 최대 체력
        public decimal PlayerHp => Player.Hp; // 메인 캐릭터 현재 체력
        public int TargetIndex => targets.Current; // 현재 대상 순번과 전멸 시 -1
        public int EnemyCount => enemyVitals.Length; // 배치한 적 수
        public bool CanContinue => Player.IsAlive && targets.HasTarget; // 양쪽 모두 생존 여부
        public BattleOutcome Outcome => Turns.Phase != BattleTurnPhase.Ended ? BattleOutcome.InProgress // 아직 최종 판정 전인 단계
            : Player.IsAlive ? BattleOutcome.Victory : BattleOutcome.Defeat; // 양측이 쓰러지면 메인의 생존 조건 적용
        public bool HasWon => Outcome == BattleOutcome.Victory; // 적 전멸로 확정된 승리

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

        internal void AdjustDebugEnemyHealth(int index, int change) // 검증용 적 체력과 공격 대상 동기화
        { // 적 체력 조정 시작
            if (!IsEnemyAlive(index)) return; // 이미 사망한 적은 기존 전투에서 유지
            enemyVitals[index].AdjustDebugHealth(change); // 보드나 피해 감산을 거치지 않는 수치 조정
            UpdateTargetAfterDamage(index); // 적 체력 0이면 실제 대상에서 제거
        } // 적 체력 조정 끝

        public void ApplyGemEffects(EffectSummary summary, Action<GemEffectKind> applied = null) // 경로의 효과와 실제 적용 결과를 순차 처리
        { // 경로 효과 적용 시작
            if (Turns.Phase != BattleTurnPhase.ResolvingPlayer) return; // 확정된 경로에서만 효과 적용
            var delay = new GemDelayBudget(maxGemDelay); // 이 경로의 적별 공통 지연 한도
            foreach (var effect in summary.Events) // 보석 연결과 연속 강화의 순서 유지
            { // 경로 효과 분기 시작
                if (effect.Kind == GemEffectKind.Heal) // 메인 캐릭터 회복 여부
                { // 회복 효과 시작
                    var before = PlayerHp; // 회복 전의 실제 체력
                    HealPlayer(effect.Amount); // 적이 모두 쓰러진 뒤의 회복도 적용
                    if (PlayerHp > before) applied?.Invoke(effect.Kind); // 체력이 실제로 늘었을 때만 적용 알림
                    continue; // 회복 대상은 메인 캐릭터 고정
                } // 회복 효과 끝
                if (effect.Kind != GemEffectKind.PhysicalDamage && effect.Kind != GemEffectKind.MagicDamage && effect.Kind != GemEffectKind.Delay) continue; // 전투 대상이 있는 효과만 처리
                if (effect.Target == EffectTarget.Single) // 현재 대상 하나에 적용
                { // 단일 대상 적용 시작
                    if (targets.HasTarget && ApplyEnemyEffect(TargetIndex, effect, delay)) applied?.Invoke(effect.Kind); // 생존 대상에 실제 적용된 효과 알림
                    continue; // 단일 대상 처리 종료
                } // 단일 대상 적용 끝

                for (var i = 0; i < EnemyCount; i++) // 화면 왼쪽에서 오른쪽으로 전체 대상 순회
                { // 전체 대상 효과 산정 시작
                    if (IsEnemyAlive(i) && ApplyEnemyEffect(i, effect, delay)) applied?.Invoke(effect.Kind); // 전체 효과에서 변경된 대상만 알림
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

        internal void FinishImmediateEffects() // 보석 확정을 기다리지 않는 효과의 상태 확정
        { // 스킬 효과 완료 시작
            var canContinue = CanContinue; // 보석 입력이 뒤따르는지 확인
            CommitVitals(finalizeShield: !canContinue); // 계속되는 턴의 보호막은 같은 턴 추가 획득에 대비해 보존
            if (!canContinue) Turns.EndDuringInput(); // 플레이어 입력 단계 중 즉시 승패 확정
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

        public bool ExecuteEnemyPhase(Action<EnemySkillData> applyBoard = null, Action<int> onAction = null) // 보드가 정리된 뒤 준비된 적 행동을 순차 실행
        { // 실제 적 단계 시작
            if (Turns.Phase != BattleTurnPhase.Enemy) return false; // 보드 정리 중이나 종료 후에는 실행하지 않음
            for (var i = 0; i < EnemyCount && Player.IsAlive; i++) // 왼쪽부터 실행하고 메인이 쓰러지면 중단
            { // 개별 적 행동 시작
                var state = enemyActions[i]; // 적마다 독립적인 카운트와 순서
                if (!IsEnemyAlive(i) || !state.IsReady) continue; // 생존하고 행동 카운트가 0인 적 확인
                var enemy = enemyDefinitions[i]; // 행동을 정의하는 원본 적 데이터
                var action = enemy == null ? null : enemy.PatternForPhase(state.Phase)[state.PatternIndex]; // 화면에서 예고한 현재 페이즈의 행동
                state.TryCompleteAction(); // 이번 행동을 소비하고 다음 패턴과 카운트로 전환
                if (action == null) continue; // 행동 에셋이 없는 규칙 테스트 값 제외
                ExecuteEnemyAction(i, enemy, action, applyBoard); // 실제 피해·상태·보드 효과 처리
                onAction?.Invoke(i); // 검증 화면에서 쓰는 적 행동 기록
            } // 개별 적 행동 끝

            return FinishEnemyPhase(); // 수치 확정과 다음 턴 또는 패배 확정
        } // 실제 적 단계 끝

        private void ExecuteEnemyAction(int index, EnemyData enemy, EnemySkillData action, Action<EnemySkillData> applyBoard) // 적 스킬 데이터로 효과 실행
        { // 적 행동 효과 시작
            switch (action.Kind) // 지정한 개별 스킬 분류 확인
            { // 개별 행동 효과 비교 시작
                case EnemyActionKind.Damage: // 메인 캐릭터에게 실제 공격
                    var scale = (decimal)action.PowerMultiplier * enemyVitals[index].AttackMultiplier; // 행동별 배율과 적 공격 상태 반영
                    ApplyPlayerDamage(BattleVitals.ScaledAttack(enemy.BaseStats, action.DamageType, scale), action.DamageType); // 메인의 방어와 보호막을 거치는 피해
                    break; // 공격 효과 완료
                case EnemyActionKind.Status when action.StatusKind == EnemyStatusKind.DamageOverTime: // 적 스킬의 지속 피해 상태
                    Player.ApplyStatus(BattleStatusKind.DamageOverTime, action.StatusAmount, action.DurationTurns); // 다음 플레이어 턴 시작부터 지정한 수치 발동
                    break; // 상태 효과 부여 완료
                case EnemyActionKind.Board: // 퍼즐 보드 대상 스킬
                    applyBoard?.Invoke(action); // 해당 스킬에 지정한 대상·수량·지속 턴 전달
                    break; // 보드 방해 효과 완료
            } // 개별 행동 효과 비교 끝
        } // 적 행동 효과 끝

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
            for (var index = 0; index < EnemyCount; index++) // 표시와 판정에 쓸 정수 체력 반영
            { // 적별 수치 확정 시작
                enemyVitals[index].Commit(finalizeShield); // 현재 적 체력과 보호막 확정
                if (IsEnemyAlive(index)) UpdateTargetAfterDamage(index); // 확정 체력이 전환 경계에 닿은 경우 페이즈 적용
            } // 적별 수치 확정 끝
        } // 체력과 보호막 확정 끝

        private bool ApplyEnemyEffect(int index, GemEffectEvent effect, GemDelayBudget delay) // 적 한 마리에게 보석 효과 적용 여부
        { // 대상 효과 시작
            if (effect.Kind == GemEffectKind.Delay) // 혼돈 보석의 행동 지연 여부
            { // 지연 처리 시작
                var amount = delay.Apply(index, (int)effect.Amount); // 대상별 상한을 적용한 실제 지연
                enemyActions[index].Delay(amount); // 실제 행동 카운트 증가
                return amount > 0; // 상한에 막힌 지연은 적용 기록 제외
            } // 지연 처리 끝

            var type = effect.Kind == GemEffectKind.PhysicalDamage ? SkillDamageType.Physical : SkillDamageType.Magic; // 보석 피해에 대응하는 방어 유형
            var beforeHp = EnemyHp(index); // 피해 전 적 체력
            var beforeShield = enemyVitals[index].Shield; // 피해 전 적 보호막
            DamageEnemy(index, type, effect.Amount * Player.AttackMultiplier); // 공격 상태와 적 방어를 순서대로 적용
            return EnemyHp(index) < beforeHp || enemyVitals[index].Shield < beforeShield; // 체력 또는 보호막 피해가 실제 발생했는지 확인
        } // 대상 효과 끝

        private void DamageEnemy(int index, SkillDamageType type, decimal amount) // 보석과 스킬의 공통 적 피해
        { // 적 피해 적용 시작
            enemyVitals[index].TakeDamage(amount, type); // 대상 방어·보호막이 적용된 피해
            UpdateTargetAfterDamage(index); // 다음 효과가 적용되기 전 대상 확인
        } // 적 피해 적용 끝

        private void UpdateTargetAfterDamage(int index) // 적 체력 변경에 따른 대상과 페이즈 갱신
        { // 공격 대상 갱신 시작
            var vitals = enemyVitals[index]; // 피해를 받은 적의 현재 체력
            if (!vitals.IsAlive) // 실제로 생명력이 소진된 적
            { // 생존 대상에서 제거 시작
                targets.MarkDefeated(index); // 사망한 적을 선택과 자동 재지정에서 제거
                return; // 처치된 보스의 패턴 전환 생략
            } // 생존 대상에서 제거 끝
            var boss = enemyDefinitions[index]?.Boss; // 등록된 페이즈 전환 조건과 패턴 원본
            if (boss != null && vitals.Hp * 100m < vitals.MaxHp * (decimal)boss.SecondPhaseHpPercent) // 최대 체력 비율 미만에서만 전환
                enemyActions[index].EnterSecondPhase(boss.SecondPhase.Count); // 기존 카운트 유지와 새 패턴 예고
        } // 공격 대상 갱신 끝
    } // 전투 상태 끝
} // 전투 데이터 끝

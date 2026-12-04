using System; // 전투 시작값 검증과 대상 변경용 난수
using System.Collections.Generic; // 배치된 적 목록
using ProjectP.Gameplay.Puzzle; // 보석 경로의 순차 효과와 지연 상한

namespace ProjectP.Gameplay.Battle // 전투 실행 데이터 영역
{ // 전투 데이터 시작
    public readonly struct BattleEnemySeed // 적 한 마리의 초기 전투 상태
    { // 적 시작 데이터 시작
        public BattleEnemySeed(int maxHp, int actionCount, int patternLength) // 적의 최대 체력과 행동 설정
        { // 시작값 구성 시작
            MaxHp = maxHp; // 최대 체력 복사
            ActionCount = actionCount; // 기본 행동 간격 복사
            PatternLength = patternLength; // 고정 행동 패턴 길이 복사
        } // 시작값 구성 끝

        public int MaxHp { get; } // 전투 시작 시 적의 최대 체력
        public int ActionCount { get; } // 적 기본 행동 카운트
        public int PatternLength { get; } // 고정 행동 순서 길이
    } // 적 시작 데이터 끝

    public sealed class BattleEncounter // 한 전투의 체력과 적 행동 및 공격 대상 상태
    { // 전투 상태 시작
        public const int MaxEnemyCount = 5; // 최대 동시 전투 적 수
        private readonly decimal[] enemyHp; // 경로에서 소수점을 유지하는 적 체력
        private readonly EnemyActionState[] enemyActions; // 적마다 독립적인 행동 상태
        private readonly TargetSelection targets; // 생존 적과 현재 대상
        private readonly int maxGemDelay; // 한 턴에 같은 적에게 적용 가능한 지연

        public BattleEncounter(int playerMaxHp, IReadOnlyList<BattleEnemySeed> enemies, int maxGemDelay, Random random) // 초기 체력과 적 배치로 전투 준비
        { // 전투 초기화 시작
            if (playerMaxHp < 1) throw new ArgumentOutOfRangeException(nameof(playerMaxHp)); // 양수 최대 체력 확인
            if (enemies == null || enemies.Count < 1 || enemies.Count > MaxEnemyCount) throw new ArgumentOutOfRangeException(nameof(enemies)); // 전투 적 수 범위 확인
            if (maxGemDelay < 0) throw new ArgumentOutOfRangeException(nameof(maxGemDelay)); // 지연 한도 확인
            PlayerMaxHp = playerMaxHp; // 회복 상한 복사
            PlayerHp = playerMaxHp; // 메인 시작 체력
            this.maxGemDelay = maxGemDelay; // 적별 지연 한도 저장
            targets = new TargetSelection(enemies.Count, random); // 왼쪽 첫 적과 난수 기반 대상 변경
            enemyHp = new decimal[enemies.Count]; // 적별 체력 배열
            enemyActions = new EnemyActionState[enemies.Count]; // 적별 행동 상태 배열
            for (var i = 0; i < enemies.Count; i++) // 배치 순서대로 각 적 초기화
            { // 개별 적 구성 시작
                var enemy = enemies[i]; // 시작값 조회
                if (enemy.MaxHp < 1) throw new ArgumentOutOfRangeException(nameof(enemies)); // 적 최대 체력 검증
                enemyHp[i] = enemy.MaxHp; // 전투 시작 시 적의 체력
                enemyActions[i] = new EnemyActionState(enemy.ActionCount, enemy.PatternLength); // 행동 간격과 순서 초기화
            } // 개별 적 구성 끝
        } // 전투 초기화 끝

        public TurnManager Turns { get; } = new TurnManager(); // 전투 턴 진행 상태
        public int PlayerMaxHp { get; } // 메인 캐릭터 최대 체력
        public decimal PlayerHp { get; private set; } // 메인 캐릭터 현재 체력
        public int TargetIndex => targets.Current; // 현재 대상 순번과 전멸 시 -1
        public int EnemyCount => enemyHp.Length; // 배치한 적 수
        public bool CanContinue => PlayerHp > 0m && targets.HasTarget; // 양쪽 모두 생존 여부

        public decimal EnemyHp(int index) => enemyHp[index]; // 순번에 해당하는 적의 체력
        public EnemyActionState EnemyAction(int index) => enemyActions[index]; // 순번에 해당하는 적의 행동 상태
        public bool IsEnemyAlive(int index) => targets.IsAlive(index); // 적의 생존 여부

        public bool StartPlayerTurn(Action<TurnStartStep> apply = null) => Turns.StartPlayerTurn(apply, () => CanContinue); // 전투 종료 상태를 고려한 플레이어 턴 시작

        public bool TrySelectTarget(int index) => Turns.Phase == BattleTurnPhase.PlayerInput && targets.Select(index); // 플레이어 입력 중에만 생존 적 선택

        public void ApplyPlayerDamage(decimal amount) => PlayerHp = Math.Max(0m, PlayerHp - Math.Max(0m, amount)); // 메인 체력에 확정 피해 적용

        public void ApplyGemEffects(EffectSummary summary) // 경로의 효과를 앞 보석부터 순차 적용
        { // 경로 효과 적용 시작
            if (Turns.Phase != BattleTurnPhase.ResolvingPlayer) return; // 확정된 경로에서만 효과 적용
            var delay = new GemDelayBudget(maxGemDelay); // 이 경로의 적별 공통 지연 한도
            foreach (var effect in summary.Events) // 보석 연결과 연속 강화의 순서 유지
            { // 경로 효과 분기 시작
                if (effect.Kind == GemEffectKind.Heal) // 메인 캐릭터 회복 여부
                { // 회복 효과 시작
                    if (PlayerHp > 0m) PlayerHp = Math.Min(PlayerMaxHp, PlayerHp + effect.Amount); // 적이 모두 쓰러진 뒤의 회복도 적용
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

        public bool FinishPlayerAction() // 보석 낙하·보충 완료 또는 턴 넘기기 처리
        { // 적 차례 준비 시작
            if (!Turns.FinishPlayerAction(CanContinue)) return false; // 중복 완료와 처리 전 완료 차단
            if (Turns.Phase != BattleTurnPhase.Enemy) return true; // 적 전멸이나 메인 처치로 전투 종료
            for (var i = 0; i < EnemyCount; i++) // 배치 순서대로 적 준비 확인
            { // 다음 행동까지 남은 턴 차감 시작
                if (IsEnemyAlive(i)) enemyActions[i].Tick(); // 살아 있는 적 카운트만 1 감소
            } // 다음 행동까지 남은 턴 차감 끝

            return true; // 플레이어 행동 완료
        } // 적 차례 준비 끝

        private void ApplyEnemyEffect(int index, GemEffectEvent effect, GemDelayBudget delay) // 적 한 마리에게 보석 효과 적용
        { // 대상 효과 시작
            if (effect.Kind == GemEffectKind.Delay) // 혼돈 보석의 행동 지연 여부
            { // 지연 처리 시작
                enemyActions[index].Delay(delay.Apply(index, (int)effect.Amount)); // 대상별 상한으로 실제 카운트 증가
                return; // 행동 지연 처리 종료
            } // 지연 처리 끝

            enemyHp[index] = Math.Max(0m, enemyHp[index] - effect.Amount); // 현재 대상의 체력만 감소
            if (enemyHp[index] == 0m) targets.MarkDefeated(index); // 다음 효과가 적용되기 전 대상 변경
        } // 대상 효과 끝
    } // 전투 상태 끝
} // 전투 데이터 끝

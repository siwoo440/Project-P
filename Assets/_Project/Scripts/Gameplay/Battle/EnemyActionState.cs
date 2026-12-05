using System; // 잘못된 행동 초기값의 예외

namespace ProjectP.Gameplay.Battle // 전투 행동 상태 영역
{ // 전투 상태 영역 시작
    public sealed class EnemyActionState // 적 한 마리의 런타임 행동 상태
    { // 런타임 상태 시작
        private readonly int baseActionCount; // 개별 적의 기본 행동 간격
        private int patternLength; // 현재 페이즈의 행동 패턴 길이

        public EnemyActionState(int baseActionCount, int patternLength) // 데이터에서 독립된 행동 상태 생성
        { // 상태 생성 시작
            if (baseActionCount < 1) throw new ArgumentOutOfRangeException(nameof(baseActionCount)); // 양수 행동 간격 요구
            if (patternLength < 1) throw new ArgumentOutOfRangeException(nameof(patternLength)); // 최소 행동 하나 요구
            this.baseActionCount = baseActionCount; // 리셋할 행동 간격 저장
            this.patternLength = patternLength; // 순환할 패턴 길이 저장
            RemainingTurns = baseActionCount; // 전투 시작 시 남은 행동 카운트
        } // 상태 생성 끝

        public int RemainingTurns { get; private set; } // 남은 행동 카운트
        public int PatternIndex { get; private set; } // 현재 예고할 행동 순번
        public int Phase { get; private set; } = 1; // 보스의 현재 페이즈 번호
        public bool IsReady => RemainingTurns == 0; // 행동 가능한 상태
        public float GaugeProgress => Math.Max(0f, 1f - (float)RemainingTurns / baseActionCount); // 지연을 반영한 행동 게이지 비율

        public void Delay(int turns) => RemainingTurns += Math.Max(0, turns); // 적의 행동을 늦추는 보석 효과

        public void Tick() => RemainingTurns = Math.Max(0, RemainingTurns - 1); // 행동 카운트 한 칸 감소

        internal void AdjustDebugCountdown(int change) => RemainingTurns = Math.Max(0, RemainingTurns + change); // 검증용 남은 행동 카운트 보정

        internal void EnterSecondPhase(int newPatternLength) // 현재 행동 카운트를 유지한 패턴 전환
        { // 보스 페이즈 전환 시작
            if (Phase == 2 || newPatternLength < 1) return; // 두 번째 페이즈의 재시작과 빈 행동 패턴 제외
            Phase = 2; // 체력이 늘어도 한 번만 진입하는 단계
            patternLength = newPatternLength; // 새 페이즈의 행동 순환 길이
            PatternIndex = 0; // 페이즈의 첫 행동부터 예고
        } // 보스 페이즈 전환 끝

        public bool TryCompleteAction() // 행동 완료 시 패턴과 카운트 갱신
        { // 완료 처리 시작
            if (!IsReady) return false; // 행동 가능 전의 잘못된 완료 거부
            PatternIndex = (PatternIndex + 1) % patternLength; // 다음 행동으로 이동하고 마지막에서 순환
            RemainingTurns = baseActionCount; // 적의 기본 행동 카운트로 복원
            return true; // 행동 상태 갱신 성공
        } // 완료 처리 끝
    } // 런타임 상태 끝
} // 전투 상태 영역 끝

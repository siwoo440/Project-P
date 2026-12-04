namespace ProjectP.Gameplay.Puzzle // 퍼즐 턴 규칙
{ // 퍼즐 영역 시작
    public enum ReleaseOutcome // 놓기 결과
    { // 결과 목록 시작
        Canceled, // 턴 유지
        Confirmed // 연결 확정
    } // 결과 목록 끝

    public sealed class PuzzleTurn // 행동력과 피버가 있는 플레이어 턴
    { // 턴 규칙 시작
        public const int MaxFeverGauge = 100; // 피버 게이지 최대치
        private const int GaugePerGem = 5; // 보석 하나의 충전량
        private const int ComboCharge = 10; // 연속 강화 경로의 추가 충전량
        private const int FeverDuration = 2; // 피버 지속 턴 수
        private const int FeverActionPoints = 3; // 피버 행동력 보너스

        public PuzzleTurn(ActionPoints actionPoints) // 행동력 규칙 설정
        { // 생성 처리 시작
            ActionPoints = actionPoints; // 행동력 보관
        } // 생성 처리 끝

        public ActionPoints ActionPoints { get; } // 행동력 상태
        public int Number { get; private set; } // 현재 턴 번호
        public bool HasActed { get; private set; } // 행동 소비 여부
        public bool CanAct => Number > 0 && !HasActed; // 현재 행동 가능 여부
        public int FeverGauge { get; private set; } // 현재 피버 게이지
        public int FeverTurnsRemaining { get; private set; } // 현재 턴을 포함한 피버 잔여 턴
        public float FeverMultiplier => FeverTurnsRemaining > 0 ? 1.5f : 1f; // 피해와 회복 배율

        public void StartTurn() // 다음 플레이어 턴 시작
        { // 턴 시작 처리
            if (FeverTurnsRemaining > 0) // 앞선 턴의 피버 여부
            { // 피버 턴 차감 시작
                FeverTurnsRemaining--; // 앞선 피버 턴 차감
                if (FeverTurnsRemaining == 0) FeverGauge = 0; // 피버 종료 후 게이지 초기화
            } // 피버 턴 차감 끝
            else if (FeverGauge == MaxFeverGauge) // 앞선 턴에 게이지 충전 완료
            { // 피버 시작 처리
                FeverTurnsRemaining = FeverDuration; // 피버 지속 턴 배정
            } // 피버 시작 끝

            Number++; // 턴 번호 증가
            HasActed = false; // 플레이어 행동 재개
            ActionPoints.StartTurn(FeverTurnsRemaining > 0 ? FeverActionPoints : 0); // 이번 턴 행동력 계산
        } // 턴 시작 끝

        public void MarkActed() => HasActed = true; // 현재 턴의 행동 소비

        public void ChargeFever(int gemCount, int comboCount) // 확정한 연결로 게이지 충전
        { // 게이지 충전 시작
            if (FeverTurnsRemaining > 0) return; // 피버 지속 중 충전 생략
            var charge = gemCount * GaugePerGem + (comboCount > 0 ? ComboCharge : 0); // 보석 수와 연속 강화 보너스
            FeverGauge = System.Math.Min(MaxFeverGauge, FeverGauge + charge); // 최대치 안에서 게이지 적립
        } // 게이지 충전 끝

        public static ReleaseOutcome DecideRelease(int pathLength, int minLength, bool outsideBoard) // 놓기 위치와 최소 연결 수 확인
        { // 놓기 판정 시작
            return !outsideBoard && pathLength >= minLength ? ReleaseOutcome.Confirmed : ReleaseOutcome.Canceled; // 보드 안에서 기준을 채운 경로 확정
        } // 놓기 판정 끝
    } // 턴 규칙 끝
} // 퍼즐 영역 끝

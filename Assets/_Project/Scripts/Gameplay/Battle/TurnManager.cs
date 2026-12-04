using System; // 턴 시작 처리와 전투 종료 확인

namespace ProjectP.Gameplay.Battle // 전투 턴 진행 영역
{ // 전투 턴 영역 시작
    public enum BattleTurnPhase // 플레이어와 적의 턴 진행 단계
    { // 턴 단계 시작
        BetweenTurns, // 다음 턴 시작 대기
        Opening, // 플레이어 턴 시작 처리
        PlayerInput, // 대상 선택과 플레이어 입력
        ResolvingPlayer, // 경로 효과와 보드 갱신 처리
        Enemy, // 적 행동 단계
        Ended // 전투 종료
    } // 턴 단계 끝

    public enum TurnStartStep // 플레이어 턴 시작 시 적용 순서
    { // 시작 처리 순서 시작
        ClearShield, // 앞선 턴의 보호막 제거
        ApplyStatuses, // 플레이어와 적의 상태 효과 발동
        CheckOutcome, // 시작 효과에 따른 전투 종료 확인
        ExpireStatuses, // 지속 턴 감소와 만료 상태 제거
        TickCooldowns, // 사용할 스킬의 남은 쿨타임 감소
        ApplyPassives, // 입력 전에 필요한 편성 패시브 반영
        PrepareFever // 피버와 보드 입력을 준비하는 단계
    } // 시작 처리 순서 끝

    public sealed class TurnManager // 실행 시스템과 화면에서 공통으로 쓰는 순수 턴 순서
    { // 턴 관리자 시작
        private static readonly TurnStartStep[] OpeningSteps = // 기획서의 플레이어 턴 시작 순서
        { // 시작 처리 순서 정의
            TurnStartStep.ClearShield, // 보호막부터 초기화
            TurnStartStep.ApplyStatuses, // 상태 효과 발동
            TurnStartStep.CheckOutcome, // 살아남은 캐릭터 확인
            TurnStartStep.ExpireStatuses, // 지속 턴과 만료 효과 처리
            TurnStartStep.TickCooldowns, // 파티 스킬 대기 시간 갱신
            TurnStartStep.ApplyPassives, // 조작 전 편성 패시브 처리
            TurnStartStep.PrepareFever // 피버 확인과 조작 준비
        }; // 시작 처리 순서 정의 끝

        public BattleTurnPhase Phase { get; private set; } // 현재 전투 턴 단계
        public int Number { get; private set; } // 플레이어 턴 번호

        public bool StartPlayerTurn(Action<TurnStartStep> apply, Func<bool> canContinue) // 순서대로 시작 효과 처리 후 입력 허용
        { // 턴 시작 처리
            if (Phase != BattleTurnPhase.BetweenTurns) return false; // 입력 턴 중 중복 시작 거부
            Phase = BattleTurnPhase.Opening; // 시작 처리 동안 입력 잠금
            Number++; // 플레이어 턴 번호 증가
            foreach (var step in OpeningSteps) // 시작 효과를 정해진 순서로 호출
            { // 순서대로 처리 시작
                apply?.Invoke(step); // 대응하는 전투 시스템에 시작 효과 요청
                if (step != TurnStartStep.CheckOutcome || canContinue()) continue; // 상태 효과 직후 전투 지속 여부 확인
                Phase = BattleTurnPhase.Ended; // 시작 효과로 승패 확정
                return false; // 종료된 턴의 입력 생략
            } // 순서대로 처리 끝

            Phase = BattleTurnPhase.PlayerInput; // 모든 시작 처리를 마친 뒤 입력 허용
            return true; // 정상 턴 시작
        } // 턴 시작 끝

        public bool BeginPlayerAction() // 확정 경로 또는 턴 넘기기의 처리 시작
        { // 플레이어 행동 시작
            if (Phase != BattleTurnPhase.PlayerInput) return false; // 시작 전과 중복 행동 거부
            Phase = BattleTurnPhase.ResolvingPlayer; // 새 입력을 잠그고 효과 처리
            return true; // 플레이어 행동 소비
        } // 플레이어 행동 끝

        public bool FinishPlayerAction(bool canContinue) // 효과와 보드 처리가 끝난 뒤 다음 단계 결정
        { // 플레이어 행동 완료 시작
            if (Phase != BattleTurnPhase.ResolvingPlayer) return false; // 처리 중이 아닌 완료 신호 무시
            Phase = canContinue ? BattleTurnPhase.Enemy : BattleTurnPhase.Ended; // 생존 여부에 따른 적 행동 진입
            return true; // 정상 완료 신호
        } // 플레이어 행동 완료 끝

        internal void EndDuringInput() // 즉시 효과로 끝난 전투의 입력 턴 종료
        { // 스킬 종료 처리 시작
            if (Phase == BattleTurnPhase.PlayerInput) Phase = BattleTurnPhase.Ended; // 보석과 적 단계를 생략한 즉시 종료
        } // 스킬 종료 처리 끝

        public bool CompleteEnemyPhase(bool canContinue = true) // 적 행동 처리를 마친 뒤 다음 플레이어 턴 대기
        { // 적 단계 완료 시작
            if (Phase != BattleTurnPhase.Enemy) return false; // 적 단계 중에만 전환 가능
            Phase = canContinue ? BattleTurnPhase.BetweenTurns : BattleTurnPhase.Ended; // 생존 상태에 맞춘 다음 턴
            return true; // 정상 적 단계 종료
        } // 적 단계 완료 끝
    } // 턴 관리자 끝
} // 전투 턴 영역 끝

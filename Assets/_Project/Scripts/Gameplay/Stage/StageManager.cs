using System; // 세션 입력 검사와 전환 이벤트
using ProjectP.Data; // 실제 스테이지 세션과 상태
using ProjectP.Gameplay.Battle; // 전투 상태가 반환한 승패 결과

namespace ProjectP.Gameplay.Stage // Gameplay 상태 관리 영역
{ // 상태 관리 영역 시작
    public sealed class StageManager // 한 스테이지의 공통 이동·전투·보상 상태
    { // 스테이지 관리자 시작
        public StageManager(SessionData session) // 전역 매니저의 전달 슬롯에서 꺼낸 세션 연결
        { // 스테이지 상태 초기화 시작
            Session = session ?? throw new ArgumentNullException(nameof(session)); // 비어 있는 세션에서 진행 금지
        } // 스테이지 상태 초기화 끝

        public SessionData Session { get; } // 상태와 메인 체력을 보관하는 세션
        public GameplayState State => Session.gameplayState; // 같은 씬의 현재 상태
        public event Action<GameplayState> StateChanged; // 공통 HUD에 새 상태 알림

        public bool TryEnterBattle() => TryTransition(GameplayState.Exploration, GameplayState.Battle); // 현재 방 전투 시작

        public bool TryRetryBattle() => TryTransition(GameplayState.Defeat, GameplayState.Battle); // 같은 방 재도전

        public bool TryContinueExploration() => TryTransition(GameplayState.Reward, GameplayState.Exploration); // 보상 확인 후 방 이동 재개

        public bool TryCompleteStage() => TryTransition(GameplayState.Reward, GameplayState.Cleared); // 종료 조건이 확정된 이후 클리어

        public bool TryFinishBattle(BattleOutcome outcome, int remainingHp) // 현재 전투의 최종 결과를 세션 상태에 반영
        { // 전투 결과 처리 시작
            if (State != GameplayState.Battle) return false; // 이미 처리했거나 전투가 아닌 결과 차단
            if (outcome == BattleOutcome.Defeat) return TryTransition(GameplayState.Battle, GameplayState.Defeat); // 방 진입 체력을 유지한 패배 상태
            if (outcome != BattleOutcome.Victory || remainingHp < 1) return false; // 생존한 메인의 승리만 처리
            Session.mainCurrentHp = remainingHp; // 승리한 전투의 체력을 다음 방까지 유지
            return TryTransition(GameplayState.Battle, GameplayState.Reward); // 보상 확인 화면으로 전환
        } // 전투 결과 처리 끝

        private bool TryTransition(GameplayState current, GameplayState next) // 유효한 Gameplay 상태 전환만 처리
        { // 씬 안 상태 변경 시작
            if (State != current) return false; // 허용되지 않는 단계의 상태 변경 거부
            Session.gameplayState = next; // 전환한 상태를 세션에 보관
            StateChanged?.Invoke(next); // 씬 재로딩 없이 공통 HUD 표시 갱신
            return true; // 유효한 상태 전환 완료
        } // 씬 안 상태 변경 끝
    } // 스테이지 관리자 끝
} // 상태 관리 영역 끝

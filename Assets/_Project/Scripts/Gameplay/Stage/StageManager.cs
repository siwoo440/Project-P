using System; // 세션 입력 검사와 전환 이벤트
using System.Collections.Generic; // 이전에 없는 세션 목록 초기화
using ProjectP.Data; // 실제 스테이지 세션과 상태
using ProjectP.Gameplay.Battle; // 전투 상태가 반환한 승패 결과
using ProjectP.Gameplay.Room; // 연결 방과 재등장 관리

namespace ProjectP.Gameplay.Stage // Gameplay 상태 관리 영역
{ // 상태 관리 영역 시작
    public sealed class StageManager // 한 스테이지의 공통 이동·전투·보상 상태
    { // 스테이지 관리자 시작
        public StageManager(SessionData session, StageData definition = null) // 세션과 스테이지 원본 배치 규칙 연결
        { // 스테이지 상태 초기화 시작
            Session = session ?? throw new ArgumentNullException(nameof(session)); // 비어 있는 세션에서 진행 금지
            Rooms = new RoomManager(Session, definition); // 새 맵 배치 또는 이전 맵 복원
            Session.battleRecords ??= new List<RoomBattleProgress>(); // 이전 세션에 비어 있는 전투 목록 초기화
            Session.shopStates ??= new List<RoomShopProgress>(); // 이전 세션에 비어 있는 상점 목록 초기화
            if (Rooms.Current?.IsBattle == true && CurrentBattle == null // 예전 세션의 조우 기록 누락 여부
                && (State == GameplayStateType.Battle || State == GameplayStateType.Defeat || State == GameplayStateType.Reward)) // 실제 조우가 진행 또는 완료된 단계
            { // 이전 기록 보완 시작
                RecordBattle(Rooms.Current).cleared = State == GameplayStateType.Reward; // 초기 전투와 완료 상태를 함께 복구
            } // 이전 기록 보완 끝
        } // 스테이지 상태 초기화 끝

        public SessionData Session { get; } // 상태와 메인 체력을 보관하는 세션
        public RoomManager Rooms { get; } // 연결 방 이동과 전투방 재등장 상태
        public RoomBattleProgress CurrentBattle => Session.battleRecords.FindLast(record => record?.roomId == Session.currentRoomIndex); // 같은 방에서 마지막으로 시작한 조우
        public GameplayStateType State => Session.gameplayState; // 같은 씬의 현재 상태
        public event Action<GameplayStateType> StateChanged; // 공통 HUD에 새 상태 알림

        public bool TryEnterBattle() // 현재 방에서 적과 만나면 전투 상태 시작
        { // 전투 진입 상태 확인 시작
            if (State != GameplayStateType.Exploration) return false; // 같은 조우의 중복 전투 기록 방지
            var room = Rooms.Current; // 현재 위치의 방 내용
            if (room != null && (!room.IsBattle || room.isEmpty)) return false; // 실제 적이 없는 방에서 전투 시작 차단
            if (room != null) RecordBattle(room); // 최초 또는 새 재등장에 대해서만 조우 등록
            return TryTransition(GameplayStateType.Exploration, GameplayStateType.Battle); // 유효한 방에서 전투 시작
        } // 전투 진입 상태 확인 끝

        private RoomBattleProgress RecordBattle(RoomData room) // 보상 정산까지 사용할 고유 방 전투 기록 생성
        { // 새 조우 기록 시작
            var record = new RoomBattleProgress // 방별로 증가하는 전투 정보
            { // 고유 전투 데이터 시작
                roomId = room.roomId, // 조우를 시작한 방
                number = (CurrentBattle?.number ?? 0) + 1, // 해당 방의 새로운 조우 번호
                entryPlayerHp = Session.mainCurrentHp, // 재도전 시 복원할 메인 체력
                respawned = room.isRespawnedBattle // 새 조우가 최초인지 재등장인지 구분
            }; // 고유 전투 데이터 끝
            Session.battleRecords.Add(record); // 이미 기록한 전투와 함께 보관
            return record; // 현재 조우에 쓰는 전투 정보
        } // 새 조우 기록 끝

        public bool TryBeginBoardAttempt(out int seed) // 현재 조우를 같은 상태에서 새 보드로 시작
        { // 전투용 보드 시드 준비 시작
            seed = 0; // 조우가 없는 경우 반환할 기본값
            var record = CurrentBattle; // 재도전에서도 동일한 전투 기록
            if (State != GameplayStateType.Battle || record == null || record.cleared) return false; // 진행할 수 있는 전투인지 확인
            record.boardAttempts++; // 현재 조우에서 생성한 보드 수
            seed = RunRandom.BoardSeed(Session.runSeed, record.roomId, record.number, record.boardAttempts); // 맵이나 재등장과 독립된 보드 시드
            return true; // 이번 전투 시도에 사용할 시드 선택
        } // 전투용 보드 시드 준비 끝

        public bool TryMoveTo(int roomId) // 연결된 방에 진입하고 현재 상황 표시
        { // 탐험 이동 시작
            if (State != GameplayStateType.Exploration || !Rooms.TryMoveTo(roomId)) return false; // 다른 상태 또는 연결 없는 이동 금지
            if (!TryEnterBattle()) StateChanged?.Invoke(State); // 적이 없는 방의 탐험 후보와 현재 위치 갱신
            return true; // 새 방으로 실제 이동
        } // 탐험 이동 끝

        public bool TryRetryBattle() // 같은 방과 조우 기록을 다시 사용
        { // 전투 재도전 시작
            if (State != GameplayStateType.Defeat) return false; // 패배한 방에서만 재도전 가능
            var record = CurrentBattle; // 최초 방 진입 당시의 기록
            if (record != null) Session.mainCurrentHp = record.entryPlayerHp; // 이미 확정한 진입 체력 복구
            return TryTransition(GameplayStateType.Defeat, GameplayStateType.Battle); // 같은 방과 조우로 다시 시작
        } // 전투 재도전 끝

        public bool TryContinueExploration() => TryTransition(GameplayStateType.Reward, GameplayStateType.Exploration); // 보상 확인 후 방 이동 재개

        public bool TryCompleteStage() => TryTransition(GameplayStateType.Reward, GameplayStateType.Cleared); // 종료 조건이 확정된 이후 클리어

        public bool TryFinishBattle(BattleOutcome outcome, int remainingHp) // 현재 전투의 최종 결과를 세션 상태에 반영
        { // 전투 결과 처리 시작
            if (State != GameplayStateType.Battle) return false; // 이미 처리했거나 전투가 아닌 결과 차단
            if (outcome == BattleOutcome.Defeat) return TryTransition(GameplayStateType.Battle, GameplayStateType.Defeat); // 방 진입 체력을 유지한 패배 상태
            if (outcome != BattleOutcome.Victory || remainingHp < 1) return false; // 생존한 메인의 승리만 처리
            Session.mainCurrentHp = remainingHp; // 승리한 전투의 체력을 다음 방까지 유지
            var record = CurrentBattle; // 실제로 완료된 조우의 전투 기록
            if (record != null) record.cleared = true; // 다음 단계에서 중복 없이 정산할 완료 기록
            Rooms.MarkBattleCleared(); // 클리어한 전투 방은 빈 방으로 저장
            return TryTransition(GameplayStateType.Battle, GameplayStateType.Reward); // 보상 확인 화면으로 전환
        } // 전투 결과 처리 끝

        private bool TryTransition(GameplayStateType current, GameplayStateType next) // 유효한 Gameplay 상태 전환만 처리
        { // 씬 안 상태 변경 시작
            if (State != current) return false; // 허용되지 않는 단계의 상태 변경 거부
            Session.gameplayState = next; // 전환한 상태를 세션에 보관
            StateChanged?.Invoke(next); // 씬 재로딩 없이 공통 HUD 표시 갱신
            return true; // 유효한 상태 전환 완료
        } // 씬 안 상태 변경 끝
    } // 스테이지 관리자 끝
} // 상태 관리 영역 끝

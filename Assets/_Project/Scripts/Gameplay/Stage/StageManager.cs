using System; // 세션 입력 검사와 전환 이벤트
using System.Collections.Generic; // 이전에 없는 세션 목록 초기화
using ProjectP.Data; // 실제 스테이지 세션과 상태
using ProjectP.Gameplay.Battle; // 전투 상태가 반환한 승패 결과
using ProjectP.Gameplay.Room; // 연결 방과 재등장 관리

namespace ProjectP.Gameplay.Stage // Gameplay 상태 관리 영역
{ // 상태 관리 영역 시작
    public sealed class StageManager // 한 스테이지의 공통 이동·전투·보상 상태
    { // 스테이지 관리자 시작
        private readonly StageData definition; // 스테이지 종료와 보상표 선택 값
        private readonly Func<string, RewardValues?> rewardLookup; // 에셋으로 지정한 임시와 영구 보상 조회
        private readonly Func<string, EventData> eventLookup; // 방 사건의 조건과 결과 원본 조회
        private readonly Func<string, StoryData> storyLookup; // 방 스토리의 페이지 원본 조회

        public StageManager(SessionData session, StageData definition = null, Func<string, RewardValues?> rewardLookup = null, Func<string, EventData> eventLookup = null, Func<string, StoryData> storyLookup = null) // 세션과 방별 원본 연결
        { // 스테이지 상태 초기화 시작
            Session = session ?? throw new ArgumentNullException(nameof(session)); // 비어 있는 세션에서 진행 금지
            this.definition = definition; // 테스트와 실제 스테이지에서 종료 규칙 선택
            this.rewardLookup = rewardLookup; // 스테이지·방별 보상 원본 조회
            this.eventLookup = eventLookup; // 배치된 사건의 설정 조회
            this.storyLookup = storyLookup; // 배치된 스토리의 원본 조회
            Rooms = new RoomManager(Session, definition); // 새 맵 배치 또는 이전 맵 복원
            Session.battleRecords ??= new List<RoomBattleProgress>(); // 이전 세션에 비어 있는 전투 목록 초기화
            Session.shopStates ??= new List<RoomShopProgress>(); // 이전 세션에 비어 있는 상점 목록 초기화
            Session.tempBuffs ??= new List<TempBuff>(); // 이전 세션의 임시 강화 목록 초기화
            Session.storyFlags ??= new List<string>(); // 이전 세션의 스토리 플래그 초기화
            if (State == GameplayStateType.Shop && Rooms.Current?.VisibleType == RoomType.Shop) ShopRules.Open(Session, Rooms.Current); // 저장된 상점 진열 재사용
            if (Rooms.Current?.IsBattle == true && CurrentBattle == null // 예전 세션의 조우 기록 누락 여부
                && (IsCombatState(State) || State == GameplayStateType.Defeat || State == GameplayStateType.Reward)) // 실제 조우가 진행 또는 완료된 단계
            { // 이전 기록 보완 시작
                RecordBattle(Rooms.Current).cleared = State == GameplayStateType.Reward; // 초기 전투와 완료 상태를 함께 복구
            } // 이전 기록 보완 끝
            if (State == GameplayStateType.Reward && CurrentBattle?.cleared == true) GrantBattleReward(CurrentBattle); // 저장한 완료 조우의 지급 기록 복원
        } // 스테이지 상태 초기화 끝

        public SessionData Session { get; } // 상태와 메인 체력을 보관하는 세션
        public RoomManager Rooms { get; } // 연결 방 이동과 전투방 재등장 상태
        public RoomBattleProgress CurrentBattle => Session.battleRecords.FindLast(record => record?.roomId == Session.currentRoomIndex); // 같은 방에서 마지막으로 시작한 조우
        public GameplayStateType State => Session.gameplayState; // 같은 씬의 현재 상태
        public RoomShopProgress CurrentShop => Session.shopStates.Find(record => record?.roomId == Session.currentRoomIndex); // 현재 방의 저장된 진열 조회
        public EventData CurrentEvent => eventLookup?.Invoke(Rooms.Current?.eventId); // 현재 방의 사건과 선택지 조회
        public StoryData CurrentStory => IsRestoringCore ? definition.CoreStory : storyLookup?.Invoke(Rooms.Current?.storyId); // 핵심 회복 또는 현재 방의 장면 조회
        public bool CanBeginCoreStory => State == GameplayStateType.Reward && IsCompletedGoalBattle && CoreStoryPending; // 보스 승리 후 아직 읽지 않은 핵심 회복 장면
        private bool CoreStoryPending => definition?.CoreStory != null && !Session.storyFlags.Contains(definition.CoreStory.CompletionFlag); // 도전 내 핵심 회복 진행 여부
        private bool IsRestoringCore => State == GameplayStateType.Story && IsCompletedGoalBattle && CoreStoryPending; // 보스를 처치한 방의 후속 스토리 상태
        internal static bool IsCombatState(GameplayStateType state) => state is GameplayStateType.Battle or GameplayStateType.Boss; // 같은 조우 흐름을 사용하는 전투와 보스 상태
        private GameplayStateType CurrentCombatState => Rooms.Current?.roomType == RoomType.Boss ? GameplayStateType.Boss : GameplayStateType.Battle; // 실제 방 종류의 전투 상태
        public event Action<GameplayStateType> StateChanged; // 공통 HUD에 새 상태 알림

        public bool RestoreCheckpointState() // 다음 게임 진입에 맞춰 마지막 저장 상태 정규화
        { // 저장 상태 복원 시작
            if (State == GameplayStateType.Reward && CurrentBattle?.cleared == true && Rooms.Current?.isEmpty == true && !IsCompletedGoalBattle) // 정산이나 핵심 회복이 남지 않은 일반 전투 방의 이어하기
            { // 클리어한 빈 방의 이동 상태 복원 시작
                Session.gameplayState = GameplayStateType.Exploration; // 보상 처리 이후 빈 방에서 이동 재개
                return true; // 화면에서 다시 표시할 새 확정 상태
            } // 클리어한 빈 방의 이동 상태 복원 끝
            if (State != GameplayStateType.Defeat || CurrentBattle == null || CurrentBattle.cleared) return false; // 진행 중 전투나 일반 방의 기존 상태 사용
            Session.mainCurrentHp = CurrentBattle.entryPlayerHp; // 패배 시도 대신 진입 직전 체력 복원
            Session.gameplayState = CurrentCombatState; // 기록한 같은 전투 종류를 새 보드로 재개
            return true; // 전투 재개 상태 준비 완료
        } // 저장 상태 복원 끝

        public bool TryEnterBattle() // 현재 방에서 적과 만나면 전투 상태 시작
        { // 전투 진입 상태 확인 시작
            if (State != GameplayStateType.Exploration) return false; // 같은 조우의 중복 전투 기록 방지
            var room = Rooms.Current; // 현재 위치의 방 내용
            if (room != null && (!room.IsBattle || room.isEmpty)) return false; // 실제 적이 없는 방에서 전투 시작 차단
            if (room != null) RecordBattle(room); // 최초 또는 새 재등장에 대해서만 조우 등록
            return TryTransition(GameplayStateType.Exploration, CurrentCombatState); // 방 종류에 맞는 전투 시작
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
            if (!IsCombatState(State) || record == null || record.cleared) return false; // 진행할 수 있는 전투인지 확인
            record.boardAttempts++; // 현재 조우에서 생성한 보드 수
            seed = RunRandom.BoardSeed(Session.runSeed, record.roomId, record.number, record.boardAttempts); // 맵이나 재등장과 독립된 보드 시드
            return true; // 이번 전투 시도에 사용할 시드 선택
        } // 전투용 보드 시드 준비 끝

        public bool TryMoveTo(int roomId) // 연결된 방에 진입하고 현재 상황 표시
        { // 탐험 이동 시작
            if (State != GameplayStateType.Exploration || !Rooms.TryMoveTo(roomId)) return false; // 다른 상태 또는 연결 없는 이동 금지
            Session.tempCurrency = (int)Math.Min(int.MaxValue, (long)Session.tempCurrency + Session.nextRoomCurrency); // 이동에 성공한 다음 방의 일회성 보상
            Session.nextRoomCurrency = 0; // 같은 재화 효과의 재사용 방지
            if (Rooms.Current.VisibleType == RoomType.Event) return TryTransition(GameplayStateType.Exploration, GameplayStateType.Event); // 이벤트 선택 패널 열기
            if (Rooms.Current.VisibleType == RoomType.Recovery) return TryTransition(GameplayStateType.Exploration, GameplayStateType.Recovery); // 회복 확인 패널 열기
            if (Rooms.Current.VisibleType == RoomType.Story) // 미처리 스토리 방 진입
            { // 같은 이야기 재생 조건 검사 시작
                var flag = CurrentStory?.CompletionFlag; // 스토리 완료 기록 또는 미등록 원본
                if (string.IsNullOrEmpty(flag) || !Session.storyFlags.Contains(flag)) return TryTransition(GameplayStateType.Exploration, GameplayStateType.Story); // 아직 끝내지 않은 스토리 시작
                Rooms.Current.isEmpty = true; // 같은 이야기가 여러 방에 배치된 경우 재생 생략
            } // 같은 이야기 재생 조건 검사 끝
            if (Rooms.Current.VisibleType == RoomType.Shop) // 현재 방문한 방의 상점 확인
            { // 무조건 상점 진입 시작
                ShopRules.Open(Session, Rooms.Current); // 비용 없이 최초 진열 또는 재방문 상태 읽기
                return TryTransition(GameplayStateType.Exploration, GameplayStateType.Shop); // 같은 씬에서 상점 열기
            } // 무조건 상점 진입 끝
            if (!TryEnterBattle()) StateChanged?.Invoke(State); // 적이 없는 방의 탐험 후보와 현재 위치 갱신
            return true; // 새 방으로 실제 이동
        } // 탐험 이동 끝

        public bool TryLeaveShop() => TryTransition(GameplayStateType.Shop, GameplayStateType.Exploration); // 구매 없이 이동 상태로 돌아가기

        public bool TryBuyShopOffer(int slot, int maxHp, Action<SessionData> persist) => ShopRules.Buy(Session, CurrentShop, slot, maxHp, persist); // 확정된 구매와 탐험 상태 저장

        public bool TryRefreshShop(Action<SessionData> persist) => ShopRules.Refresh(Session, CurrentShop, persist); // 진열 갱신을 한 번 저장

        public bool TryChooseEvent(int slot, int maxHp, Action<SessionData> persist) // 정식 선택지의 조건 검사와 일괄 반영
        { // 이벤트 선택 시작
            if (State != GameplayStateType.Event || Rooms.Current?.VisibleType != RoomType.Event) return false; // 미해결 이벤트 방에서만 선택 허용
            var choices = CurrentEvent?.Choices; // 해당 이벤트의 원본 데이터에서 표시한 선택
            if (choices == null || choices.Count == 0) return CommitEvent(null, maxHp, persist); // 제거되거나 누락된 원본의 안전한 이동 복귀
            if (slot < 0 || slot >= Math.Min(choices.Count, EventData.MaxChoices)) return false; // 게임에 공개한 범위의 선택만 허용
            var choice = choices[slot]; // 실행할 실제 사건 선택지
            return CanChooseEvent(Session, choice, maxHp) && CommitEvent(choice, maxHp, persist); // 데이터 조건을 통과한 경우만 해당 효과 저장
        } // 이벤트 선택 끝

        internal static bool CanChooseEvent(SessionData session, EventChoice choice, int maxHp) => choice != null && session.tempCurrency >= choice.Cost // 비용을 감당할 수 있는지 검사
            && (!choice.RequiresWound || session.mainCurrentHp < maxHp); // 부상 필요 조건에 맞는지 검사

        private bool CommitEvent(EventChoice choice, int maxHp, Action<SessionData> persist) // 선택 완료·체력·재화·다음 방 효과의 원자적 저장
        { // 사건 결과 적용 시작
            var room = Rooms.Current; // 이번 선택이 끝나는 실제 방
            var before = (Session.mainCurrentHp, Session.tempCurrency, Session.nextRoomCurrency, Session.tempBuffs.Count, room.eventChoiceId); // 파일 실패 시 필요한 원래 값
            var gain = (long)Session.tempCurrency + (choice?.Currency ?? 0) - (choice?.Cost ?? 0); // 선택에 따른 순재화 증가량
            var pending = (long)Session.nextRoomCurrency + (choice?.NextRoomCurrency ?? 0); // 다음 방에 남길 효과
            var heal = (long)maxHp * (choice?.HealPercent ?? 0) / 100; // 원본에 지정된 최대 체력 비율 회복
            if (heal > 0) Session.mainCurrentHp = (int)Math.Min(maxHp, Session.mainCurrentHp + heal); // 현재 메인 체력에 정해진 결과 적용
            Session.tempCurrency = (int)Math.Min(int.MaxValue, gain); // 선택 결과의 임시 재화
            Session.nextRoomCurrency = (int)Math.Min(int.MaxValue, pending); // 다음 방으로 유지되는 효과
            var buff = choice?.Buff; // 다음 전투용 효과 원본
            if (!string.IsNullOrEmpty(buff?.buffId)) Session.tempBuffs.Add(new TempBuff { buffId = buff.buffId, value = buff.value, remainingBattles = buff.remainingBattles }); // 원본과 분리한 임시 효과
            room.eventChoiceId = choice?.Id ?? string.Empty; // 어떤 선택으로 해결했는지 기록
            room.isEmpty = true; // 해결한 방의 후속 재방문에서 선택 중복 방지
            Session.gameplayState = GameplayStateType.Exploration; // 결과 확정과 함께 이동 상태 복귀
            try // 세션 전체 결과를 한 파일로 확정
            { // 정상 저장 시작
                persist(Session); // 사건 선택과 보상 거래 저장
            } // 정상 저장 끝
            catch // 저장 실패 시 해당 사건의 상태 원복
            { // 원래 사건 상태 복구 시작
                Session.mainCurrentHp = before.mainCurrentHp; // 직전 체력 복원
                Session.tempCurrency = before.tempCurrency; // 직전 재화 복원
                Session.nextRoomCurrency = before.nextRoomCurrency; // 직전 다음 방 효과 복원
                if (Session.tempBuffs.Count > before.Count) Session.tempBuffs.RemoveAt(before.Count); // 이번에 추가한 효과만 제거
                room.eventChoiceId = before.eventChoiceId; // 직전 선택 기록 복원
                room.isEmpty = false; // 선택할 수 있는 사건 상태 복원
                Session.gameplayState = GameplayStateType.Event; // 이벤트 패널을 열린 상태로 유지
                throw; // 실패를 호출 화면에 전달
            } // 원래 사건 상태 복구 끝
            return true; // 이벤트 선택의 확정 성공
        } // 사건 결과 적용 끝

        public int RecoveryAmount(int maxHp) // 현재 체력과 방 설정에 맞는 실제 회복량
        { // 회복 수치 확정 시작
            var room = Rooms.Current; // 현재 회복 방의 도전 사본
            var rate = room?.recoveryPercent ?? 0; // 현재 방의 최대 체력 비율
            if (rate == 0 && room?.templateId != null && definition != null) // 회복 수치가 저장되기 전의 방 복원
            { // 원래 방 템플릿의 수치 조회 시작
                foreach (var template in definition.RoomPool) // 이 스테이지의 방 원본 확인
                { // 템플릿 일치 검사 시작
                    if (template?.Id == room.templateId) rate = template.RecoveryPercent; // 기존 방 키로 원본 회복 비율 복원
                } // 템플릿 일치 검사 끝
            } // 원래 방 템플릿의 수치 조회 끝
            var updated = (long)maxHp * Math.Clamp(rate, 0, 100) / 100; // 최대 체력 비례 정수 수치
            return (int)Math.Min(Math.Max(0, maxHp - Session.mainCurrentHp), updated); // 현재 잃은 체력이 회복 상한
        } // 회복 수치 확정 끝

        public bool TryRecover(int maxHp, Action<SessionData> persist) // 실제 회복 소비와 체크포인트 적용
        { // 회복 확인 처리 시작
            if (State != GameplayStateType.Recovery || Rooms.Current?.VisibleType != RoomType.Recovery) return false; // 현재 미처리 회복 방만 허용
            return CommitRoomProgress(RecoveryAmount(maxHp), Rooms.Current.storyPage, GameplayStateType.Exploration, null, persist); // 회복과 사용 완료를 한 번에 확정
        } // 회복 확인 처리 끝

        public bool TryBeginCoreStory(Action<SessionData> persist) // 보스 승리의 후속 핵심 회복 장면 저장
        { // 핵심 회복 진입 시작
            return CanBeginCoreStory && CommitRoomProgress(0, 0, GameplayStateType.Story, null, persist); // 보스 방을 비운 채 회복 장면의 첫 페이지 준비
        } // 핵심 회복 진입 끝

        public bool TryAdvanceStory(Action<SessionData> persist) // 현재 장면의 다음 페이지 또는 종료 적용
        { // 이야기 진행 시작
            var core = IsRestoringCore; // 일반 장면과 핵심 회복의 복귀 상태 구분
            if (State != GameplayStateType.Story || (!core && Rooms.Current?.VisibleType != RoomType.Story)) return false; // 스토리 방과 보스의 후속 장면만 진행
            var story = CurrentStory; // 실제 재생 중인 스토리 원본
            var page = Rooms.Current.storyPage; // 이미 표시한 대화의 배열 번호
            var finished = page >= (story?.Pages.Count ?? 0) - 1; // 다음 페이지 없이 이동으로 돌아가는 시점
            GameplayStateType? nextState = finished ? core ? GameplayStateType.Reward : GameplayStateType.Exploration : null; // 완료 여부와 정산 또는 이동 복귀
            return CommitRoomProgress(0, finished ? page : page + 1, nextState, story?.CompletionFlag, persist); // 읽던 위치나 완료 플래그의 확정
        } // 이야기 진행 끝

        private bool CommitRoomProgress(int heal, int page, GameplayStateType? nextState, string flag, Action<SessionData> persist) // 회복과 이야기 확인의 공통 저장 경계
        { // 방 상호작용 저장 시작
            var room = Rooms.Current; // 이전 상태를 복구할 현재 방
            var before = (Session.mainCurrentHp, room.storyPage, room.isEmpty, Session.gameplayState); // 쓰기 실패 시 유지할 이전 값
            var addedFlag = nextState.HasValue && !string.IsNullOrEmpty(flag) && !Session.storyFlags.Contains(flag); // 끝까지 본 새 이야기의 플래그 확인
            Session.mainCurrentHp += heal; // 실제 방에서 회복한 정수 체력
            room.storyPage = page; // 다음에 표시할 대화 페이지
            if (addedFlag) Session.storyFlags.Add(flag); // 이야기 완료 플래그를 세션에 한 번 추가
            if (nextState.HasValue) // 체크포인트가 확정할 상태 전환 존재
            { // 완료한 방의 탐험 전환 시작
                room.isEmpty = true; // 사용한 회복이나 스토리 재실행 차단
                Session.gameplayState = nextState.Value; // 상호작용 이후 탐험 또는 챕터 정산 상태
            } // 완료한 방의 탐험 전환 끝
            try // 모든 변경을 현재 도전과 함께 저장
            { // 체크포인트 쓰기 시작
                persist(Session); // 다시 진입해도 이어질 선택과 회복 확정
            } // 체크포인트 쓰기 끝
            catch // 저장 장애에서 상태가 진행되지 않도록 원복
            { // 이전 방 상태 복구 시작
                Session.mainCurrentHp = before.mainCurrentHp; // 회복 이전 체력
                room.storyPage = before.storyPage; // 직전에 표시한 페이지
                room.isEmpty = before.isEmpty; // 방의 사용 상태
                Session.gameplayState = before.gameplayState; // 직전 화면 상태
                if (addedFlag) Session.storyFlags.Remove(flag); // 방금 추가한 이야기 기록 제거
                throw; // 현재 화면에 오류 전달
            } // 이전 방 상태 복구 끝
            return true; // 방 상호작용 저장 성공
        } // 방 상호작용 저장 끝

        public bool TryRetryBattle() // 같은 방과 조우 기록을 다시 사용
        { // 전투 재도전 시작
            if (State != GameplayStateType.Defeat) return false; // 패배한 방에서만 재도전 가능
            var record = CurrentBattle; // 최초 방 진입 당시의 기록
            if (record != null) Session.mainCurrentHp = record.entryPlayerHp; // 이미 확정한 진입 체력 복구
            return TryTransition(GameplayStateType.Defeat, CurrentCombatState); // 같은 방의 전투 종류로 다시 시작
        } // 전투 재도전 끝

        public bool TryContinueExploration() => !IsCompletedGoalBattle && TryTransition(GameplayStateType.Reward, GameplayStateType.Exploration); // 목표 전투가 아닌 방의 보상 이후 탐험 재개

        public bool CanCompleteStage => State == GameplayStateType.Reward && IsCompletedGoalBattle && !CoreStoryPending; // 핵심 회복 확인을 마친 목표 방 보상만 정산

        private bool IsCompletedGoalBattle // 현재 방의 전투 결과에 스테이지 종료 조건 적용
        { // 스테이지 정산 조건 시작
            get // 보상 확인 이후 영구 정산 가능 여부
            { // 현재 방 상태 확인 시작
                var room = Rooms.Current; // 현재 보상을 받은 방
                return !Session.stageRewardSettled && CurrentBattle?.cleared == true // 완료된 유효 조우와 미정산 세션
                    && room != null && Session.map?.goalRoomId == room.roomId // 지정한 목표 위치의 실제 전투
                    && (room.roomType == RoomType.Boss || definition?.CompleteOnGoalBattle == true); // 챕터 보스 또는 종료 조건을 지정한 스테이지
            } // 현재 방 상태 확인 끝
        } // 스테이지 정산 조건 끝

        public bool TrySettleStage(SaveData candidate, Action<SaveData> persist) // 정산한 새 저장 후보를 확정한 뒤 스테이지 완료
        { // 스테이지 보상 확정 시작
            if (!CanCompleteStage) return false; // 올바른 완료 조건과 같은 도전의 중복 검사
            var values = rewardLookup?.Invoke(definition?.RewardTableId) ?? RewardSettlement.DefaultStage; // 스테이지 보상표와 기본 정산 수치 선택
            if (!RewardSettlement.TryApplyStage(Session, candidate, values, out var result)) return false; // 유효한 네 편성의 보상과 최초 완료 기록 준비
            var unlockedId = ""; // 이번에 처음으로 등록한 신규 캐릭터 식별자
            if (definition?.BossRoom != null) // 챕터의 마지막 스테이지 정산
            { // 다음 챕터와 캐릭터 등록 시작
                if (definition.ChapterNumber is > 0 and < StageData.ChapterCount) candidate.currentChapter = Math.Max(candidate.currentChapter, definition.ChapterNumber + 1); // 새 챕터 개방 또는 이전 진행 유지
                if (CharacterRoster.TryUnlock(candidate, definition.ChapterUnlock)) unlockedId = definition.ChapterUnlock.Id; // 새 캐릭터를 같은 저장 후보에 등록
            } // 다음 챕터와 캐릭터 등록 끝
            persist(candidate); // 성장과 최초 기록을 하나의 저장으로 기록
            Session.stageRewardSettled = true; // 저장 성공 시에만 이 도전의 정산 종료
            Session.settledExperience = result.Experience; // 클리어 화면의 경험치 지급량
            Session.settledGrowthCurrency = result.Growth; // 클리어 화면의 총 성장 재화
            Session.settledFirstBonus = result.FirstBonus; // 최초 보상 증가량 표시
            Session.settledUnlockedCharacterId = unlockedId; // 한 번만 해금된 캐릭터 결과 표시
            Session.pendingExperience = 0; // 정산을 마친 누적 경험치 비움
            Session.pendingGrowthCurrency = 0; // 정산을 마친 누적 성장 재화 비움
            Session.tempCurrency = 0; // 스테이지 안에서만 쓰는 재화 소멸
            Session.nextRoomCurrency = 0; // 끝난 도전에서 예약한 방 효과 소멸
            Session.tempBuffs.Clear(); // 종료한 스테이지의 임시 강화 소멸
            return TryTransition(GameplayStateType.Reward, GameplayStateType.Cleared); // 정산 뒤 허브 복귀 화면으로 전환
        } // 스테이지 보상 확정 끝

        public bool TryFinishBattle(BattleOutcome outcome, int remainingHp) // 현재 전투의 최종 결과를 세션 상태에 반영
        { // 전투 결과 처리 시작
            var combat = State; // 실제 보스 또는 일반 전투 상태
            if (!IsCombatState(combat)) return false; // 이미 처리했거나 전투가 아닌 결과 차단
            if (outcome == BattleOutcome.Defeat) return TryTransition(combat, GameplayStateType.Defeat); // 방 진입 체력을 유지한 패배 상태
            if (outcome != BattleOutcome.Victory || remainingHp < 1) return false; // 생존한 메인의 승리만 처리
            var record = CurrentBattle; // 실제로 완료된 조우의 전투 기록
            Session.mainCurrentHp = remainingHp; // 승리한 전투의 체력을 다음 방까지 유지
            foreach (var buff in Session.tempBuffs) // 승리로 완료한 전투의 임시 강화 수명 처리
            { // 남은 전투 수 차감 시작
                if (buff?.remainingBattles > 0) buff.remainingBattles--; // 적용한 전투만 소비하고 영구 임시 강화 유지
            } // 남은 전투 수 차감 끝
            Session.tempBuffs.RemoveAll(buff => buff == null || buff.remainingBattles == 0); // 끝난 효과와 비어 있는 저장 항목 제거
            GrantBattleReward(record); // 현재 승리로 새로 받은 강화는 다음 전투부터 적용
            if (record != null) record.cleared = true; // 다음 단계에서 중복 없이 정산할 완료 기록
            Rooms.MarkBattleCleared(); // 클리어한 전투 방은 빈 방으로 저장
            return TryTransition(combat, GameplayStateType.Reward); // 보상 확인 화면으로 전환
        } // 전투 결과 처리 끝

        private void GrantBattleReward(RoomBattleProgress record) // 현재 전투 방이 지정한 승리 보상 준비
        { // 조우 보상 조회 시작
            var room = Rooms.Current; // 보상과 방 종류를 확인할 현재 위치
            if (room == null) return; // 보상 데이터가 없는 규칙 검증 전투 제외
            var values = rewardLookup?.Invoke(room.rewardId) ?? RewardSettlement.DefaultBattle(room.roomType); // 묶음 원본 또는 기획서 기본 방 보상
            RewardSettlement.GrantBattle(Session, record, values); // 실제 수치 지급과 지급 상태를 세션에 함께 기록
        } // 조우 보상 조회 끝

        private bool TryTransition(GameplayStateType current, GameplayStateType next) // 유효한 Gameplay 상태 전환만 처리
        { // 씬 안 상태 변경 시작
            if (State != current) return false; // 허용되지 않는 단계의 상태 변경 거부
            Session.gameplayState = next; // 전환한 상태를 세션에 보관
            StateChanged?.Invoke(next); // 씬 재로딩 없이 공통 HUD 표시 갱신
            return true; // 유효한 상태 전환 완료
        } // 씬 안 상태 변경 끝
    } // 스테이지 관리자 끝
} // 상태 관리 영역 끝

using System; // 표시할 정수 체력과 전투 종료 수치
using System.IO; // 방 체크포인트의 저장 오류 처리
using ProjectP.Core; // 씬 사이 세션 전달과 MainHub 복귀
using ProjectP.Data; // 공통 HUD에 반영할 스테이지 상태
using ProjectP.Gameplay.Battle; // 정식 게임과 개발 씬의 공통 전투 관리자
using ProjectP.Gameplay.Puzzle; // 상태가 바뀌어도 유지할 실제 보석 보드
using ProjectP.UI; // 기존 볼륨 설정 패널
using TMPro; // 상단 정보와 메인 체력 텍스트
using UnityEngine; // 실제 Gameplay 씬 컴포넌트와 상태 패널
using UnityEngine.InputSystem; // F5 디버그 창 키보드 단축키
using UnityEngine.UI; // 상태별 이동과 설정 버튼

namespace ProjectP.Gameplay.Stage // Gameplay 공통 화면 영역
{ // 화면 영역 시작
    public sealed class GameplayUIController : MonoBehaviour // 같은 씬 안에서 상태 패널만 바꾸는 뷰
    { // Gameplay 화면 시작
        private static readonly (int X, int Y)[] MoveDirections = { (-1, 0), (0, 1), (1, 0), (0, -1) }; // 좌·상·우 고정 자리와 아래 연결
        [SerializeField] private Image battleBackground; // 탐험과 전투의 스테이지별 배경
        [SerializeField] private TMP_Text boardLockHint; // 입력이 잠긴 퍼즐판의 다음 행동 문구
        [SerializeField] private GameplayMinimapView minimap; // 현재 위치와 방문 기록만 그리는 미니맵
        [SerializeField] private HudNumberView turnNumber; // 상단 중앙의 전투 턴 숫자 패널
        [SerializeField] private FeverGaugeView combatFever; // 보드 오른쪽의 세로 피버 패널
        [SerializeField] private RectTransform actionPoints; // 턴 넘기기 전에 읽을 행동력 탭
        [SerializeField] private TMP_Text debugInfo; // F5로 열어 보는 스테이지와 전투 정보
        [SerializeField] private TMP_Text saveWarning; // 자동 저장 실패 때만 표시하는 공통 안내
        [SerializeField] private TMP_Text health; // 좌하단 메인 캐릭터와 체력
        [SerializeField] private Image mainPortrait; // 메인 캐릭터의 실제 초상화
        [SerializeField] private RectTransform mainHealthFill; // 메인 캐릭터의 체력 막대 채움
        [SerializeField] private TMP_Text runCurrency; // 현재 스테이지에서만 쓰는 임시 재화
        [SerializeField] private HudNumberView runCurrencyValue; // 임시 재화 잔액을 표시하는 공용 숫자 그림
        [SerializeField] private TMP_Text rewardInfo; // 이번 전투의 실제 지급 수치
        [SerializeField] private TMP_Text clearInfo; // 스테이지 완료의 영구 정산 내역
        [SerializeField] private Button[] skills; // 오른쪽 대표 스킬 슬롯 네 개
        [SerializeField] private Button rainbowSkillsOpen; // 무지개 보석 기술 선택 창 열기
        [SerializeField] private GameObject rainbowSkillsPanel; // 보석 기술 설명과 선택 창
        [SerializeField] private Button rainbowSkillsClose; // 무지개 보석 기술 선택 창 닫기
        [SerializeField] private Button[] rainbowClickChoices; // 보석 한 개의 클릭 스킬 버튼
        [SerializeField] private Button[] rainbowUltimateChoices; // 보석 세 개의 궁극기 버튼
        [SerializeField] private GameObject[] rainbowClickIndicators; // 클릭 스킬 선택 표시
        [SerializeField] private GameObject[] rainbowUltimateIndicators; // 궁극기 선택 표시
        [SerializeField] private Image[] skillPortraits; // 슬롯별 캐릭터 초상화
        [SerializeField] private Image[] skillIcons; // 슬롯별 대표 스킬 그림
        [SerializeField] private Sprite swordIcon; // 물리 공격의 검 아이콘
        [SerializeField] private Sprite arcaneIcon; // 마법 공격의 별 아이콘
        [SerializeField] private Sprite shieldIcon; // 보호막과 방어의 방패 아이콘
        [SerializeField] private Sprite crystalsIcon; // 보드 조작의 결정 아이콘
        [SerializeField] private Button[] roomButtons; // 현재 방에 연결된 이동 방향 버튼
        [SerializeField] private PuzzleManager puzzle; // 정식 Gameplay의 실제 퍼즐 보드
        [SerializeField] private EnemyHudView[] enemies; // 전투 상황 영역의 적 카드
        [SerializeField] private Button battlePass; // 현재 플레이어 턴 넘기기
        [SerializeField] private TMP_Text battleError; // 전투 데이터 누락 표시
        [SerializeField] private GameObject[] statePanels; // 이동·전투·보상·패배·완료 패널
        [SerializeField] private GameObject noSessionPanel; // 직접 씬을 열었을 때의 진입 안내
        [SerializeField] private Button continueReward; // 보상 확인 이후 이동 버튼
        [SerializeField] private Button retry; // 같은 방 전투 재도전 버튼
        [SerializeField] private Button clearedReturn; // 스테이지 완료 후 MainHub 복귀
        [SerializeField] private Button missingReturn; // 세션이 없을 때 MainHub 복귀
        [SerializeField] private Button settingsButton; // 공통 설정 열기 버튼
        [SerializeField] private SettingsPanel settings; // 타이틀과 같은 볼륨 설정 창
        [SerializeField] private Button[] shopOffers; // 네 가지 상품의 구매 버튼
        [SerializeField] private Button shopRefresh; // 비용을 표시할 갱신 버튼
        [SerializeField] private Button shopLeave; // 구매 없이 탐험으로 돌아가기
        [SerializeField] private TMP_Text shopStatus; // 현재 방 상점의 상태와 저장 오류
        [SerializeField] private TMP_Text eventTitle; // 이벤트 이름
        [SerializeField] private TMP_Text eventDescription; // 선택 전 상황 안내
        [SerializeField] private Button[] eventOptions; // 표시 순서대로 연결한 선택 버튼
        [SerializeField] private TMP_Text recoveryText; // 현재 방의 실제 회복 체력 표시
        [SerializeField] private Button recoveryConfirm; // 회복 확정과 탐험 복귀
        [SerializeField] private TMP_Text storyTitle; // 대화 페이지가 속한 장면 이름
        [SerializeField] private TMP_Text storyText; // 현재 대사와 진행 페이지
        [SerializeField] private Image storyIllustration; // 장면의 선택적인 중앙 삽화
        [SerializeField] private Button storyNext; // 다음 대화 또는 장면 종료
        [SerializeField] private GameplayTutorial tutorial; // 실제 입력에 반응하는 안내와 보드 피드백
        private BattleManager battleManager; // 현재 방 전투를 실행하는 공통 관리자
        private EnemyData[] activeEnemies; // 현재 방이 지정한 적 에셋 순서
        private int stageMaxHp; // 편성 패시브를 반영해 표시할 최대 체력
        private bool checkpointFailed; // 화면에 표시할 최근 자동 저장 오류 상태

        public StageManager Stage { get; private set; } // 현재 씬에서만 소유할 스테이지 상태 관리자

        private void Start() // Boot 완료 후 전달 슬롯에서 세션 꺼내기
        { // Gameplay 씬 초기화 시작
            var database = GameServices.Data.Database; // 방에 지정된 적과 파티 스킬 원본
            battleManager = new BattleManager(puzzle, database, autoEnemyPhase: true); // 플레이어 보드 처리 후 실제 적을 자동 실행
            battleManager.Changed += OnBattleChanged; // 전투 HUD와 결과 전환 연결
            battleManager.GemEffectApplied += tutorial.RecordAppliedGem; // 실제 HP·행동 카운트에 적용된 속성 학습 연결
            puzzle.TurnStateChanged += RefreshBoardLock; // 퍼즐의 입력 가능 여부가 바뀔 때 회색 안내 갱신
            BindRainbowSkills(); // 무지개 보석 창과 기술 선택 입력 연결
            var session = GameServices.Game.TakePendingSession(); // MainHub가 넘긴 세션을 한 번만 수신
            if (session != null) // 진입할 스테이지가 준비된 경우
            { // 스테이지 시작 준비
                var definition = database.GetStage(session.stageId); // 세션이 요청한 스테이지 정의
                var background = definition?.BattleBackground; // 새 도전과 이어하기에 같은 스테이지 그림 선택
                if (battleBackground != null && background != null) // 배경이 없는 에셋의 기본 화면 유지
                { // 스테이지 배경 연결 시작
                    battleBackground.sprite = background; // 배경 이미지에 현재 스테이지 그림 지정
                    battleBackground.GetComponent<AspectRatioFitter>().aspectRatio = background.rect.width / background.rect.height; // 원본 비율로 화면 채우기
                } // 스테이지 배경 연결 끝
                Stage = new StageManager(session, definition, id => database.GetReward(id)?.Values, database.GetEvent, database.GetStory); // 세션과 현재 방 콘텐츠 구성
                stageMaxHp = session.party?.main != null && session.party.passives?.Count == PartyFormation.PassiveSlotCount // 저장한 정상 편성 검사
                    ? new BattleParty(database, session.party).MainStats.MaxHp : session.party?.main?.maxHp ?? 0; // 탐험과 상점에서 전투와 같은 최대 체력 사용
                var restored = Stage.RestoreCheckpointState(); // 저장한 일반 전투 보상 방을 이동 화면으로 복원
                Stage.StateChanged += OnStageChanged; // 상태 전환과 실제 전투 진입 연결
                ApplyStageState(Stage.State, restored || StageManager.IsCombatState(Stage.State)); // 복원한 일반·보스 전투의 새 보드 시도 저장
            } // 스테이지 시작 준비 끝
            else Render(GameplayStateType.Exploration); // 직접 진입에서 세션 안내 표시
            tutorial.Initialize(puzzle, Stage); // 저장한 튜토리얼 진행과 현재 보드 연결

            continueReward.onClick.AddListener(ContinueReward); // 보상 확인 후 이동 또는 스테이지 정산
            retry.onClick.AddListener(() => Stage?.TryRetryBattle()); // 현재 방의 전투 상태에 재진입
            clearedReturn.onClick.AddListener(ReturnToMainHub); // 완료 화면에서 허브로 돌아가기
            missingReturn.onClick.AddListener(ReturnToMainHub); // 진입 정보가 없을 경우 허브로 돌아가기
            settingsButton.onClick.AddListener(settings.Open); // 공통 볼륨 설정 패널 표시
            battlePass.onClick.AddListener(() => battleManager.TryAdvance()); // 열린 플레이어 턴을 실제로 넘기기
            shopLeave.onClick.AddListener(() => // 상점에서 실제로 나간 뒤 첫 상점 완료
            { // 상점 이용 기록 시작
                if (Stage?.TryLeaveShop() == true) FirstPlayProgress.Record(FirstPlayStep.Shop); // 구매 여부와 무관한 실제 상점 이용
            }); // 상점 이용 기록 끝
            shopRefresh.onClick.AddListener(() => ChangeShop(null)); // 방당 한 번의 진열 갱신
            for (var index = 0; index < shopOffers.Length; index++) // 실제 상품 버튼마다 거래 연결
            { // 구매 버튼 연결 시작
                var slot = index; // 해당 버튼의 고정 슬롯
                shopOffers[index].onClick.AddListener(() => ChangeShop(slot)); // 현재 슬롯 구매 요청
            } // 구매 버튼 연결 끝
            for (var index = 0; index < eventOptions.Length; index++) // 선택 버튼을 대응하는 사건 설정에 연결
            { // 이벤트 버튼 연결 시작
                var slot = index; // 버튼별 고정 선택 순서
                eventOptions[index].onClick.AddListener(() => CommitInteraction(() => Stage.TryChooseEvent(slot, stageMaxHp, GameServices.Save.SaveCheckpoint))); // 선택 조건의 확인과 저장
            } // 이벤트 버튼 연결 끝
            recoveryConfirm.onClick.AddListener(() => CommitInteraction(() => Stage.TryRecover(stageMaxHp, GameServices.Save.SaveCheckpoint))); // 회복 결과를 저장한 뒤 이동
            storyNext.onClick.AddListener(() => CommitInteraction(() => Stage.TryAdvanceStory(GameServices.Save.SaveCheckpoint))); // 다음 대화 위치 또는 완료 저장
            for (var i = 0; i < skills.Length; i++) // 대표 스킬 버튼마다 슬롯 연결
            { // 대표 스킬 입력 등록 시작
                var slot = i; // 현재 버튼에 해당하는 대표 스킬 순번
                skills[i].onClick.AddListener(() => // 공통 턴 제한을 거쳐 스킬 실행
                { // 대표 스킬 사용 결과 처리 시작
                    if (battleManager.TryUseSkill(slot)) tutorial.Record(TutorialAction.Skill); // 성공한 대표 스킬 사용만 완료로 기록
                }); // 대표 스킬 사용 결과 처리 끝
            } // 대표 스킬 입력 등록 끝

            for (var i = 0; i < enemies.Length; i++) // 적마다 공격 대상 선택 입력 연결
            { // 적 카드의 대상 선택 등록 시작
                var index = i; // 해당 카드의 실제 적 배치 번호
                enemies[i].GetComponent<Button>().onClick.AddListener(() => // 눌린 생존 적을 대상으로 지정
                { // 공격 대상 결과 처리 시작
                    if (battleManager.TrySelectTarget(index)) tutorial.Record(TutorialAction.Target); // 실제 대상 선택 성공 기록
                }); // 공격 대상 결과 처리 끝
            } // 적 카드의 대상 선택 등록 끝

            for (var i = 0; i < roomButtons.Length; i++) // 연결 방향별 이동 동작 등록
            { // 연결 방 이동 버튼 등록 시작
                var slot = i; // 표시할 연결 방향의 순번
                roomButtons[i].onClick.AddListener(() => Move(slot)); // 현재 방과 연결된 대상 선택
            } // 연결 방 이동 버튼 등록 끝
        } // Gameplay 씬 초기화 끝

        private void LateUpdate() // 화면 갱신을 마친 뒤 첫 플레이 안내와 실제 버튼 위치 맞춤
        { // 현재 게임 상태 안내 시작
            if (Stage == null || !tutorial.CanShowFirstPlay || settings.gameObject.activeSelf || rainbowSkillsPanel?.activeSelf == true || GameServices.Scenes.IsLoading) // 다른 창과 씬 전환 중에는 안내 잠시 숨김
            { // 새 안내를 표시하지 않는 상태 처리 시작
                tutorial.HideFirstPlay(); // 이전에 열었던 손과 대사 제거
                return; // 이 프레임의 안내를 갱신하지 않음
            } // 새 안내를 표시하지 않는 상태 처리 끝
            var state = Stage.State; // 현재 스테이지의 실제 표시 화면
            if (state == GameplayStateType.Exploration && !FirstPlayProgress.Has(FirstPlayStep.Move)) tutorial.ShowFirstPlay(FirstPlayLesson.Move, FirstPlayMoveButton(), (RectTransform)minimap.transform.parent); // 이동 화살표와 오른쪽 위 미니맵 안내
            else if (state == GameplayStateType.Shop && !FirstPlayProgress.Has(FirstPlayStep.Shop)) tutorial.ShowFirstPlay(FirstPlayLesson.Shop, shopLeave, runCurrency.rectTransform); // 구매를 강제하지 않는 골드와 상점 설명
            else if (state == GameplayStateType.Reward && !FirstPlayProgress.Has(FirstPlayStep.Victory)) tutorial.ShowFirstPlay(FirstPlayLesson.Victory, continueReward, rewardInfo.rectTransform); // 실제 지급을 확인하는 첫 보상 버튼
            else if (state == GameplayStateType.Cleared && !FirstPlayProgress.Has(FirstPlayStep.Growth)) tutorial.ShowFirstPlay(FirstPlayLesson.Settlement, clearedReturn, clearInfo.rectTransform); // 정산 결과 확인과 허브 복귀 안내
            else if (StageManager.IsCombatState(state) && battleManager.Encounter != null) // 실제 조우가 열린 전투에서만 보석 안내 진행
            { // 전투 안내 대상 선택 시작
                var active = battleManager.Encounter; // 현재 선택된 적과 메인 체력 원본
                var target = active.TargetIndex >= 0 ? enemies[active.TargetIndex] : null; // 이미 처치된 카드 대신 현재 생존 대상
                var skill = Array.Find(skills, button => button.isActiveAndEnabled && button.interactable); // 실제로 사용할 수 있는 대표 스킬
                tutorial.ShowBattleGuide(target, target?.FirstPlayIntent, battlePass, actionPoints, skill, combatFever, rainbowSkillsOpen, active.PlayerHp < active.PlayerMaxHp); // 플레이어 턴과 회복 가능 여부에 맞춘 시범
            } // 전투 안내 대상 선택 끝
            else tutorial.HideFirstPlay(); // 이벤트·패배나 이미 완료한 탐색에서 안내 숨김
        } // 현재 게임 상태 안내 끝

        private Button FirstPlayMoveButton() // 처음 선택할 실제 이동 방향을 정함
        { // 이동 시범 방향 확인 시작
            Button fallback = null; // 전투 방으로 바로 이어지지 않을 때의 첫 연결
            for (var index = 0; index < roomButtons.Length; index++) // 화면에 보이는 실제 네 방향 검사
            { // 연결된 방의 시범 대상 판단 시작
                var next = ConnectedRoom(index); // 현재 방향에서 실제로 갈 수 있는 방
                if (next == null) continue; // 연결되지 않은 이동 버튼 제외
                fallback ??= roomButtons[index]; // 실제 연결에서 중립적인 첫 방향 기록
                if (next.IsBattle) return roomButtons[index]; // 첫 실습에서 바로 갈 수 있는 전투 방을 추천
            } // 연결된 방의 시범 대상 판단 끝
            return fallback; // 먼저 다른 방을 만나도 실제 탐색 유지
        } // 이동 시범 방향 확인 끝

        private void Update() // 프레임에서 한 번 들어온 디버그 단축키 처리
        { // 개발자 창 토글 시작
            if (debugInfo == null || Keyboard.current?.f5Key.wasPressedThisFrame != true) return; // F5를 누른 순간만 창 전환
            var panel = debugInfo.transform.parent.gameObject; // 왼쪽 위 개발자 패널
            panel.SetActive(!panel.activeSelf); // 현재 상태에 따라 개발자 창 열기 또는 닫기
            RefreshDebugInfo(); // 새로 열었을 때 현재 스테이지와 전투 정보 표시
        } // 개발자 창 토글 끝

        private void OnDestroy() // Gameplay에서 나갈 때 세션 이벤트 정리
        { // 씬 종료 처리 시작
            if (puzzle != null) puzzle.TurnStateChanged -= RefreshBoardLock; // 파괴한 화면의 보드 입력 구독 정리
            if (Stage != null) Stage.StateChanged -= OnStageChanged; // 상태 HUD 콜백 해제
            if (battleManager != null) // Boot를 거쳐 실제 전투 시스템을 시작했는지 확인
            { // 전투 콜백 구독 해제 시작
                battleManager.Changed -= OnBattleChanged; // 전투 HUD 콜백 해제
                battleManager.GemEffectApplied -= tutorial.RecordAppliedGem; // 실제 보석 효과 기록의 이벤트 해제
                battleManager.Dispose(); // 파괴된 씬의 보드 입력 구독 정리
            } // 전투 콜백 구독 해제 끝
        } // 씬 종료 처리 끝

        private void OnStageChanged(GameplayStateType state) => ApplyStageState(state, true); // 실제 방·전투 결과 전환과 자동 저장 연결

        private void ApplyStageState(GameplayStateType state, bool checkpoint) // 방 상태에 맞춰 전투를 시작하거나 정리
        { // 스테이지 상태 전환 시작
            if (StageManager.IsCombatState(state)) // 일반 전투와 보스 전투의 공통 진입
            { // 현재 방 전투 시작
                StartRoomBattle(); // 실제 편성과 적 배치로 새 보드 생성
            } // 현재 방 전투 시작 끝
            if (checkpoint && state is GameplayStateType.Exploration or GameplayStateType.Battle or GameplayStateType.Boss or GameplayStateType.Reward or GameplayStateType.Shop or GameplayStateType.Event or GameplayStateType.Recovery or GameplayStateType.Story) SaveCheckpoint(); // 이동과 방 패널 진입의 자동 저장
            if (!StageManager.IsCombatState(state) && battleManager.Party != null) // 승패 이후 현재 전투에서 나가는 경우
            { // 이전 전투 정리 시작
                activeEnemies = null; // 화면에서 이전 적 배치 해제
                battleManager.StopBattle(); // 보드 입력 잠금과 공통 HUD 갱신
                return; // 공통 전투 변경 이벤트에서 다시 표시
            } // 이전 전투 정리 끝
            Render(state); // 새 상황 패널과 공통 HUD 갱신
        } // 스테이지 상태 전환 끝

        private void SaveCheckpoint() // 보드 시도·방 결과·보상과 현재 세션을 확정
        { // Gameplay 이어하기 저장 시작
            try // 방 재등장과 상태 변경 후 정상 스냅샷 저장
            { // 도전 자동 저장 시작
                GameServices.Save.SaveCheckpoint(Stage.Session); // 현재 맵·방·전투 결과와 임시 재화 저장
                checkpointFailed = false; // 자동 저장 성공 후 이전 오류 표시 닫기
            } // 도전 자동 저장 끝
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) // 기존 저장을 유지하는 파일 오류 처리
            { // 체크포인트 저장 실패 시작
                checkpointFailed = true; // HUD에 최근 저장 실패를 알릴 상태
                Debug.LogWarning($"[GameplayUIController] 자동 저장 실패 {error.GetType().Name}"); // 원인 종류만 기록
            } // 체크포인트 저장 실패 끝
        } // Gameplay 이어하기 저장 끝

        private void StartRoomBattle() // 방 데이터로 정식 Gameplay의 실제 전투 시작
        { // 전투 방 준비 시작
            var ids = Stage.Rooms.Current?.enemyIds; // 이번 방의 적 배치 목록
            if (ids == null || ids.Count < 1 || ids.Count > enemies.Length) // 가능한 교전 규모인지 확인
            { // 방이 잘못 등록된 경우 표시
                battleError.text = "이 방의 적 배치 데이터가 없습니다."; // 조작 불가 사유
                return; // 빈 적 목록으로 전투 시작 방지
            } // 방이 잘못 등록된 경우 표시 끝

            var entries = new EnemyData[ids.Count]; // 실제 적 에셋의 배치 순서
            for (var i = 0; i < entries.Length; i++) // 방에 나타난 적의 카탈로그 참조 찾기
            { // 개별 적 정의 연결 시작
                entries[i] = GameServices.Data.Database.GetEnemy(ids[i]); // 일치하는 실제 적 정의
                if (entries[i] != null) continue; // 등록된 적 에셋은 다음 검사 진행
                battleError.text = $"적 데이터가 없습니다. {ids[i]}"; // 누락된 적 식별자 안내
                return; // 등록되지 않은 적을 전투에 넣지 않음
            } // 개별 적 정의 연결 끝

            if (!Stage.TryBeginBoardAttempt(out var seed)) // 세션이 기록한 새 보드 시도 확인
            { // 현재 조우를 열 수 없는 경우
                battleError.text = "선택한 방의 전투 기록을 열 수 없습니다."; // 복원할 전투 기록 확인 안내
                return; // 기록된 조우 없이 중복 전투 시작 방지
            } // 현재 조우를 열 수 없는 경우 끝
            battleError.text = ""; // 새 전투 준비 성공 후 오류 표시 해제
            activeEnemies = entries; // HUD와 전투에 같은 적 순서 사용
            var practice = FirstPlayProgress.ShowAutomatically && !FirstPlayProgress.Has(FirstPlayStep.Connect); // 첫 연결 실습에만 이어지는 초기 경로 보장
            battleManager.StartBattle(Stage.Session.party, entries, Stage.CurrentBattle.entryPlayerHp, seed, Stage.Session.tempBuffs, practice); // 기록한 체력과 보드 난수로 첫 실습 또는 정상 조우 시작
        } // 전투 방 준비 끝

        private void OnBattleChanged() // 실제 턴·적 상태 표시와 종료 처리
        { // 전투 상태 갱신 시작
            if (Stage == null) return; // 스테이지를 받기 전에 발생한 화면 이벤트 제외
            var active = battleManager.Encounter; // 현재 전투의 실제 결과
            if (active != null) stageMaxHp = active.PlayerMaxHp; // 패시브 최대 체력을 전투 이후에도 표시
            if (active != null && active.Outcome != BattleOutcome.InProgress // 보석 보충 또는 스킬의 즉시 승패 확정 확인
                && Stage.TryFinishBattle(active.Outcome, (int)active.PlayerHp)) return; // 보상이나 재도전 화면으로 한 번만 전환
            Render(Stage.State); // 현재 턴·체력·스킬 대기 상태 갱신
        } // 전투 상태 갱신 끝

        private void Render(GameplayStateType state) // 상황별 패널과 공통 세션 정보 표시
        { // 공통 HUD 갱신 시작
            var session = Stage?.Session; // 실제 진행 중인 스테이지 세션
            var hasStage = session != null; // 유효한 진입 세션 여부
            if (battleBackground != null) battleBackground.gameObject.SetActive(battleBackground.sprite != null && hasStage); // 첫 탐험부터 같은 스테이지 배경 표시
            RefreshBoardLock(); // 현재 상황에 따라 이동·전투·결과 안내 표시
            if (minimap != null) // 정식 씬의 미니맵 연결 확인
            { // 지도 표시 갱신 시작
                minimap.transform.parent.gameObject.SetActive(hasStage); // 도전 중에만 위쪽 지도 패널 표시
                minimap.Show(session); // 이동으로 공개한 방과 현재 위치 반영
            } // 지도 표시 갱신 끝
            noSessionPanel.SetActive(!hasStage); // 세션이 없을 때 입장 안내
            var panelIndex = PanelIndex(state); // 기존 상태 enum 값과 조립 순서를 구분
            for (var i = 0; i < statePanels.Length; i++) statePanels[i].SetActive(hasStage && i == panelIndex); // 현재 Gameplay 상태 패널만 표시
            if (state == GameplayStateType.Shop) RenderShop(); // 진열과 구매 가능 상태 표시
            if (state == GameplayStateType.Event) RenderEvent(); // 사건 원본과 조건에 맞는 선택지 표시
            if (state == GameplayStateType.Recovery) recoveryText.text = $"회복량 {Stage.RecoveryAmount(stageMaxHp)} HP"; // 현재 메인 캐릭터의 실제 회복량
            if (state == GameplayStateType.Story) RenderStory(); // 스토리의 현재 페이지 복원

            var character = session?.party?.main; // 공통 메인 캐릭터 능력치 사본
            var active = battleManager.Encounter; // 지금 공통 HUD에 표시할 실제 전투
            var inCombat = hasStage && StageManager.IsCombatState(state) && active != null; // 전투·보스 상태에서 열린 조우 확인
            if (turnNumber != null) // 정식 씬의 턴 숫자 패널을 연결한 경우
            { // 전투 턴 표시 시작
                turnNumber.transform.parent.gameObject.SetActive(inCombat); // 전투 턴이 없는 화면에서 패널 숨김
                if (inCombat) turnNumber.Show(active.Turns.Number); // 실제 턴 번호를 공용 숫자 그림에 전달
            } // 전투 턴 표시 끝
            if (combatFever != null) combatFever.gameObject.SetActive(inCombat); // 전투 중에만 보드 옆 피버 표시
            if (saveWarning != null) saveWarning.gameObject.SetActive(checkpointFailed); // 자동 저장 실패 때만 일반 화면에 표시
            RefreshDebugInfo(); // 열린 개발자 창에만 현재 방과 전투 변화 반영
            var hp = active?.PlayerHp ?? (state == GameplayStateType.Defeat ? 0 : session?.mainCurrentHp ?? 0); // 현재 전투 체력 또는 결과 상태 체력
            var shield = active?.Player.Shield > 0m ? $"\n보호막 {Math.Floor(active.Player.Shield)}" : ""; // 이번 턴의 보호막 추가 표시
            health.text = character == null ? "메인 캐릭터" : $"HP {Math.Max(hp > 0m ? 1m : 0m, Math.Floor(hp))} / {stageMaxHp}{shield}"; // 캐릭터 식별은 초상화로 표시하고 체력과 보호막만 표기
            mainHealthFill.anchorMax = new Vector2(stageMaxHp > 0 ? Mathf.Clamp01((float)hp / stageMaxHp) : 0f, 1f); // 실제 체력 비율의 막대 표시
            ShowPartyPortrait(mainPortrait, GameServices.Data.Database.GetCharacter(character?.characterId)); // 현재 메인으로 편성한 캐릭터 초상화
            runCurrency.text = hasStage ? runCurrencyValue == null ? $"RunCurrency {session.tempCurrency}" : "RunCurrency" : ""; // 재화 이름과 기존 씬의 문자형 잔액 지원
            if (runCurrencyValue != null) // 정식 씬의 재화 숫자를 연결한 경우
            { // 재화 숫자 표시 시작
                runCurrencyValue.gameObject.SetActive(hasStage); // 진행 중인 스테이지에서만 잔액 표시
                if (hasStage) runCurrencyValue.Show(session.tempCurrency); // 전투와 이동에서 같은 실제 잔액 표시
            } // 재화 숫자 표시 끝
            RenderReward(session); // 현재 조우의 지급 결과와 클리어 정산 표시
            RenderSkills(session); // 대표 스킬 이름과 쿨타임 표시
            RenderRainbowSkills(); // 현재 턴의 무지개 보석 기술 선택 상태 표시
            RenderEnemies(active); // 현재 전투에 등장하는 적과 행동 예고 표시
            RenderDirections(); // 연결된 방의 실제 이동 방향만 표시
        } // 공통 HUD 갱신 끝

        private void BindRainbowSkills() // 무지개 기술 선택 창의 클릭 연결
        { // 선택 창 버튼 연결 시작
            if (rainbowSkillsPanel == null) return; // 무지개 창 연결이 없는 기존 씬 지원
            rainbowSkillsOpen.onClick.AddListener(OpenRainbowSkills); // 안내와 현재 기술 선택 열기
            rainbowSkillsClose.onClick.AddListener(CloseRainbowSkills); // 선택을 유지하며 게임 화면 복귀
            BindRainbowSkillChoices(rainbowClickChoices, false); // 클릭 스킬 선택 입력 연결
            BindRainbowSkillChoices(rainbowUltimateChoices, true); // 궁극기 선택 입력 연결
        } // 선택 창 버튼 연결 끝

        private void BindRainbowSkillChoices(Button[] choices, bool ultimate) // 한 종류의 선택 버튼에 기술 연결
        { // 기술 순서와 클릭 입력 연결 시작
            for (var index = 0; index < choices.Length; index++) // 기술 목록 순서로 버튼 처리
            { // 기술 버튼 한 개 연결 시작
                var skillIndex = index; // 클릭할 때 사용할 고정 기술 순번
                choices[index].onClick.AddListener(() => // 열린 창에서만 기술 변경 요청
                { // 클릭으로 선택 변경 시작
                    if (rainbowSkillsPanel.activeInHierarchy) battleManager.TrySelectRainbowSkill(ultimate, skillIndex); // 실제 전투 관리자에 선택 전달
                }); // 클릭으로 선택 변경 끝
            } // 기술 버튼 한 개 연결 끝
        } // 기술 순서와 클릭 입력 연결 끝

        private void OpenRainbowSkills() // 현재 적용한 두 기술과 효과 설명 열기
        { // 모달 열기 시작
            if (!rainbowSkillsOpen.isActiveAndEnabled || !rainbowSkillsOpen.interactable || !battleManager.CanSelectRainbowSkills) return; // 선택 가능한 상태의 입력만 처리
            rainbowSkillsPanel.SetActive(true); // 퍼즐 입력을 가리는 기술 선택 창 표시
            RenderRainbowSkills(); // 열자마자 장착한 두 기술 표시
            rainbowClickChoices[battleManager.RainbowClickSkillIndex].Select(); // 키보드 탐색 시작점을 현재 클릭 스킬로 이동
        } // 모달 열기 끝

        private void CloseRainbowSkills() // 기술 선택을 유지하며 창 닫기
        { // 모달 닫기 시작
            rainbowSkillsPanel.SetActive(false); // 선택 창과 바깥 입력 방지 막 숨김
            rainbowSkillsOpen.Select(); // 키보드 탐색 시작점을 창 열기 버튼으로 복귀
        } // 모달 닫기 끝

        private void RenderRainbowSkills() // 탐험과 플레이어 입력의 무지개 기술 표시
        { // 무지개 기술 표시 시작
            if (rainbowSkillsPanel == null) return; // 무지개 창 연결이 없는 기존 씬 지원
            var visible = Stage != null && (Stage.State == GameplayStateType.Exploration || StageManager.IsCombatState(Stage.State)); // 탐험과 전투에서 기술 설정 제공
            var canSelect = visible && battleManager.CanSelectRainbowSkills; // 보석 연결 전 선택 가능 여부
            rainbowSkillsOpen.gameObject.SetActive(visible); // 기술을 설정할 수 있는 상황에서 버튼 표시
            rainbowSkillsOpen.interactable = canSelect; // 보석 처리 중 기술 선택 잠금
            if (!canSelect) rainbowSkillsPanel.SetActive(false); // 결과 전환이나 보석 처리 중 열린 창 닫기
            if (!rainbowSkillsPanel.activeSelf) return; // 닫힌 창의 선택 표시 생략
            ShowRainbowSkillSelection(rainbowClickIndicators, battleManager.RainbowClickSkillIndex); // 적용 중인 클릭 스킬 표시
            ShowRainbowSkillSelection(rainbowUltimateIndicators, battleManager.RainbowUltimateSkillIndex); // 적용 중인 궁극기 표시
        } // 무지개 기술 표시 끝

        private static void ShowRainbowSkillSelection(GameObject[] indicators, int selectedIndex) // 한 종류에서 선택한 기술만 강조
        { // 선택 표시 갱신 시작
            for (var index = 0; index < indicators.Length; index++) indicators[index].SetActive(index == selectedIndex); // 각 기술의 선택 표시 켜기 또는 끄기
        } // 선택 표시 갱신 끝

        private void RefreshDebugInfo() // 열린 개발자 창의 읽기 전용 스테이지 정보 갱신
        { // 디버그 정보 표시 시작
            if (debugInfo == null || !debugInfo.isActiveAndEnabled) return; // 닫힌 창의 문구 조합과 갱신 생략
            var session = Stage?.Session; // 실제로 진행 중인 스테이지 세션
            if (session == null) // 스테이지 세션 없이 씬을 직접 연 경우
            { // 빈 세션 표시 시작
                debugInfo.text = "진행 중인 스테이지가 없습니다."; // 세션 초기화 상태 안내
                return; // 진입 전에는 방과 전투 수치 조회 생략
            } // 빈 세션 표시 끝

            var room = Stage.Rooms.Current; // 현재 입장한 방의 실제 데이터
            var roomName = room == null ? "방 데이터 없음" : $"방 {session.currentRoomIndex + 1} · {RoomLabel(room.VisibleType)}"; // 도착한 방 번호와 유형
            var details = $"{session.stageId}\n{roomName} · {Stage.State}\n맵 시드 {session.runSeed}"; // 스테이지 식별과 재현에 필요한 정보
            var active = battleManager.Encounter; // 현재 열린 조우와 턴 정보
            if (active != null && StageManager.IsCombatState(Stage.State)) // 실제 일반·보스 전투 화면인지 확인
            { // 현재 전투 수치 추가 시작
                details += $"\n전투 턴 {active.Turns.Number} · 보드 시드 {puzzle.Seed}\n행동력 {puzzle.ActionPointLimit} · 피버 {puzzle.FeverGauge}/{PuzzleTurn.MaxFeverGauge}"; // 현재 조우와 퍼즐 재현 정보
            } // 현재 전투 수치 추가 끝
            debugInfo.text = checkpointFailed ? details + "\n자동 저장 실패" : details; // 현재 세션과 저장 상태 표시
        } // 디버그 정보 표시 끝

        private void RenderReward(SessionData session) // 실제로 지급한 방과 스테이지 보상 안내
        { // 보상 화면 갱신 시작
            if (session == null) return; // 진행 중 스테이지가 없는 화면 제외
            var record = Stage.CurrentBattle; // 현재 방의 마지막 전투 지급 기록
            var respawn = record?.respawned == true ? "재등장 전투 · " : ""; // 반값 보상의 전투 유형 안내
            rewardInfo.text = record?.rewardClaimed == true ? $"{respawn}RunCurrency +{record.grantedRunCurrency}" : "보상을 확인합니다."; // 이미 확정한 실제 지급 수치 표시
            continueReward.GetComponentInChildren<TMP_Text>().text = Stage.CanBeginCoreStory ? "핵심 회복" : Stage.CanCompleteStage ? "정산" : "계속"; // 보스 이후 회복 장면 또는 결과 안내
            var firstBonus = session.settledFirstBonus > 0 ? $" · 최초 보상 +{session.settledFirstBonus}" : ""; // 최초 추가 재화 표시
            var unlocked = string.IsNullOrEmpty(session.settledUnlockedCharacterId) ? "" : $" · 신규 캐릭터 {session.settledUnlockedCharacterId}"; // 같은 저장에 등록한 신규 해금 안내
            clearInfo.text = $"편성 캐릭터 경험치 +{session.settledExperience}  ·  GrowthCurrency +{session.settledGrowthCurrency}{firstBonus}{unlocked}"; // 디스크에 확정한 정산 결과 표시
        } // 보상 화면 갱신 끝

        private void ContinueReward() // 보상에서 다음 방 또는 스테이지 종료로 진행
        { // 보상 버튼 처리 시작
            if (Stage == null) return; // 세션 없는 상태에서 보상 조작 차단
            if (Stage.CanBeginCoreStory) // 아직 회복하지 않은 챕터 핵심
            { // 핵심 회복 후속 장면 시작
                CommitInteraction(() => // 마지막 방의 실제 스토리 전환과 보상 확인
                { // 핵심 스토리 진입 완료 검사
                    if (!Stage.TryBeginCoreStory(GameServices.Save.SaveCheckpoint)) return false; // 스토리 시작이나 저장이 실패한 경우 기록 생략
                    FirstPlayProgress.Record(FirstPlayStep.Victory); // 실제 보상 화면 확인
                    return true; // 정상 후속 대사로 전환 완료
                }); // 핵심 스토리 진입 완료 검사 끝
                return; // 회복 장면을 마친 뒤 정산
            } // 핵심 회복 후속 장면 끝
            if (!Stage.CanCompleteStage) // 이 조우가 스테이지 완료 조건을 충족하지 않은 경우
            { // 탐험 재개 시작
                if (Stage.TryContinueExploration()) FirstPlayProgress.Record(FirstPlayStep.Victory); // 실제 방 보상 확인과 연결 방향 복귀 후 기록
                return; // 정산 호출 생략
            } // 탐험 재개 끝

            try // 정산 보상과 첫 클리어 기록을 한 번에 저장
            { // 영구 보상 저장 시작
                var save = GameServices.Save; // 전역 저장 데이터의 실제 서비스
                var candidate = save.CopyForUpdate(); // 보상과 첫 플레이 정산을 같은 저장에 기록
                if (FirstPlayProgress.Enabled) candidate.firstPlaySteps |= FirstPlayStep.Victory | FirstPlayStep.Settlement; // 정산 성공 시 실제 완료 상태 반영
                if (!Stage.TrySettleStage(candidate, save.Commit)) rewardInfo.text = "정산할 편성 정보를 확인하세요."; // 새 저장 후보를 확정한 뒤 결과 표시
            } // 영구 보상 저장 끝
            catch (Exception failure) // 저장하지 못한 경우 세션을 보상 화면에 유지
            { // 저장 실패 표시 시작
                Debug.LogWarning($"[GameplayUIController] 스테이지 정산 실패 {failure.GetType().Name}"); // 문제 종류 기록
                rewardInfo.text = "정산을 저장하지 못했습니다. 다시 시도하세요."; // 다시 시도 가능한 상태 안내
            } // 저장 실패 표시 끝
        } // 보상 버튼 처리 끝

        private void RenderSkills(SessionData session) // 공통 대표 스킬 슬롯의 실제 가용성 표시
        { // 스킬 HUD 갱신 시작
            var party = battleManager.Party; // 이 방 전투의 쿨타임 상태
            var hasConnection = puzzle.Connection.Count > 0; // 보석 입력 진행 여부
            for (var i = 0; i < skills.Length; i++) // 네 대표 스킬 슬롯 글자 갱신
            { // 스킬 슬롯 표시 시작
                var passives = session?.party?.passives; // 실제 스테이지의 패시브 편성
                var slot = i == 0 ? session?.party?.main : passives != null && i - 1 < passives.Count ? passives[i - 1] : null; // 메인과 패시브 순서의 자리 찾기
                var character = GameServices.Data.Database.GetCharacter(slot?.characterId); // 현재 슬롯에 배치된 캐릭터 원본
                var skill = party?.SkillAt(i) ?? CharacterProfileService.FindSkill(character, slot?.skillId); // 전투 중과 탐험에서 같은 대표 스킬 정보
                var remaining = party?.RemainingTurns(i) ?? 0; // 대표 스킬의 실제 남은 쿨타임
                var label = skill?.EffectPreviewName ?? (slot == null ? "빈 슬롯" : "대표 스킬"); // 내부 캐릭터 ID 대신 스킬 효과 안내
                if (remaining > 0) label += $"\n{remaining}턴"; // 사용까지 남은 턴 안내
                skills[i].GetComponentInChildren<TMP_Text>().text = label; // 효과 이름과 쿨타임 표기
                ShowPartyPortrait(skillPortraits[i], character); // 실제로 배치된 슬롯의 초상화
                ShowSkillIcon(skillIcons[i], skill); // 해당 대표 스킬의 시각 기호
                skills[i].interactable = party?.CanUse(i, battleManager.Encounter, hasConnection) == true; // 파티 턴 제한과 현재 조작 가능 여부
            } // 스킬 슬롯 표시 끝
        } // 스킬 HUD 갱신 끝

        private static void ShowPartyPortrait(Image image, CharacterData character) // 편성에 연결한 초상 또는 유형 아이콘
        { // 파티 초상 표시 시작
            var type = character?.Archetype switch // 아직 초상화가 없는 캐릭터의 유형
            { // 유형별 기본 아이콘 선택 시작
                CharacterArchetype.Physical => GemType.Physical, // 물리형 상징
                CharacterArchetype.Magic => GemType.Magic, // 마법형 상징
                CharacterArchetype.Survival => GemType.Heal, // 생존형 상징
                _ => GemType.Balance // 보드 제어형 상징
            }; // 유형별 기본 아이콘 선택 끝
            var fallback = GameServices.Data.Database.GetGem(type); // 기존 보석 아이콘과 유형 색상
            image.sprite = character != null ? character.Portrait ?? fallback?.Icon : null; // 원본 초상 또는 유형 아이콘
            image.color = character?.Portrait != null ? Color.white : fallback?.Color ?? Color.white; // 초상은 원색으로 표시
            image.enabled = image.sprite != null; // 편성하지 않은 슬롯의 이미지 숨김
        } // 파티 초상 표시 끝

        private void ShowSkillIcon(Image image, SkillData skill) // 실제 스킬 효과에 맞춘 아이콘과 색상
        { // 대표 스킬 그림 선택 시작
            var (sprite, color) = skill?.EffectKind switch // 효과 종류와 피해 유형에 맞는 그림
            { // 스킬 아이콘 종류 선택 시작
                SkillEffectKind.Damage when skill.DamageType == SkillDamageType.Physical => (swordIcon, new Color32(255, 173, 155, 255)), // 물리 공격
                SkillEffectKind.Damage => (arcaneIcon, new Color32(153, 207, 255, 255)), // 마법 공격
                SkillEffectKind.Shield or SkillEffectKind.GrantStatus => (shieldIcon, new Color32(161, 239, 197, 255)), // 보호막과 상태 효과
                SkillEffectKind.Heal => (GameServices.Data.Database.GetGem(GemType.Heal)?.Icon, new Color32(161, 239, 197, 255)), // 체력 회복
                SkillEffectKind.GrantActionPoints => (GameServices.Data.Database.GetGem(GemType.Balance)?.Icon, new Color32(255, 218, 153, 255)), // 행동력 증가
                SkillEffectKind.CreateGems or SkillEffectKind.ConvertGems or SkillEffectKind.RandomizeGems => (crystalsIcon, new Color32(217, 182, 255, 255)), // 보석 생성과 변환
                _ => (null, new Color32(255, 255, 255, 255)) // 비어 있는 대표 스킬
            }; // 스킬 아이콘 종류 선택 끝
            image.sprite = sprite; // 실제 스킬의 아이콘 지정
            image.color = color; // 같은 역할의 시각적 색상
            image.enabled = sprite != null; // 없는 스킬 그림 숨김
        } // 대표 스킬 그림 선택 끝

        private void RenderEnemies(BattleEncounter active) // 현재 방의 살아 있는 적과 입력 상태 표시
        { // 적 HUD 표시 시작
            var canSelect = active?.Turns.Phase == BattleTurnPhase.PlayerInput; // 공격 대상을 고를 수 있는 턴 여부
            battlePass.interactable = canSelect; // 적 처리나 낙하 중 턴 넘기기 잠금
            var placedCount = active?.EnemyCount ?? 0; // 카드를 배정받은 전투원 수
            var aliveCount = 0; // 화면을 차지할 생존 적 수
            for (var i = 0; i < placedCount; i++) // 전투 원본 순서로 생존 확인
            { // 생존 수 집계 시작
                if (active.IsEnemyAlive(i)) aliveCount++; // 처치된 적의 자리 제외
            } // 생존 수 집계 끝
            var width = aliveCount > 0 ? Mathf.Min(478f, (1700f - 18f * (aliveCount - 1)) / aliveCount) : 0f; // 생존 수에 맞춘 카드 폭
            var displayIndex = 0; // 빈자리를 뺀 화면 배치 순번
            for (var i = 0; i < enemies.Length; i++) // 원래 적 번호를 유지한 카드 갱신
            { // 개별 적 카드 화면 반영 시작
                var card = enemies[i]; // 고정 적 번호에 연결된 HUD 카드
                var visible = i < placedCount && active.IsEnemyAlive(i); // 현재 살아 있는 적만 표시 대상
                card.GetComponent<Button>().interactable = visible && canSelect; // 숨긴 카드와 적 처리 중 클릭 잠금
                card.gameObject.SetActive(visible); // 처치된 적의 그림과 클릭 영역 제거
                if (!visible) continue; // 빈자리는 배치 순번에서 제외
                card.PlaceInGameplay(width, (displayIndex - (aliveCount - 1) * 0.5f) * (width + 18f)); // 생존 적을 빈틈없이 가운데 정렬
                displayIndex++; // 다음 생존 적의 화면 위치
                card.Show(activeEnemies[i], active.EnemyHp(i), active.EnemyAction(i), battleManager.Party.MainStats); // 원래 적 번호의 체력과 행동 표시
                card.ShowSelection(active.TargetIndex == i); // 움직인 카드에서도 같은 공격 대상 강조
            } // 개별 적 카드 화면 반영 끝
        } // 적 HUD 표시 끝

        private void RefreshBoardLock() // 퍼즐판을 쓸 수 없는 상태에서 다음 행동 안내
        { // 보드 잠금 안내 시작
            if (boardLockHint == null) return; // 잠금 안내가 연결되지 않은 씬 제외
            var hint = Stage?.State switch // 실제 게임 상황에 맞는 다음 행동 선택
            { // 상황별 문구 시작
                null => "허브로 돌아가 스테이지를 선택하세요.", // 스테이지 없이 게임 씬에 들어온 경우
                GameplayStateType.Exploration => "화살표를 눌러 이동할 방을 선택하세요.", // 탐험의 연결 방향 안내
                GameplayStateType.Battle or GameplayStateType.Boss when puzzle.CanAct || puzzle.IsResolving => null, // 입력 또는 보석 처리 애니메이션 중에는 보드 표시
                GameplayStateType.Battle or GameplayStateType.Boss when !string.IsNullOrEmpty(battleError.text) => "위의 전투 안내를 확인하세요.", // 현재 전투를 시작하지 못한 경우
                GameplayStateType.Battle or GameplayStateType.Boss => "다음 플레이어 턴을 기다리세요.", // 적 행동 등으로 잠긴 턴
                GameplayStateType.Reward => "위의 전투 보상을 확인하세요.", // 전투 보상 확인과 정산 안내
                GameplayStateType.Defeat => "재도전 버튼으로 전투를 다시 시작하세요.", // 패배한 방의 재도전 안내
                GameplayStateType.Cleared => "스테이지 결과를 확인하고 허브로 돌아가세요.", // 클리어 후 다음 단계 안내
                GameplayStateType.Shop => "상품을 구매하거나 상점에서 나가세요.", // 상점 이용 안내
                GameplayStateType.Event => "위의 이벤트에서 행동을 선택하세요.", // 이벤트 선택지 안내
                GameplayStateType.Recovery => "위에서 회복을 확인하세요.", // 회복 방의 다음 조작 안내
                GameplayStateType.Story => "위의 이야기를 계속 읽으세요.", // 스토리 대화 진행 안내
                _ => "위의 진행 안내를 확인하세요." // 추가 상태에도 공통 안내 제공
            }; // 상황별 문구 끝
            boardLockHint.transform.parent.gameObject.SetActive(hint != null); // 유효한 안내가 있을 때만 반투명 가림막 표시
            if (hint != null) boardLockHint.text = hint; // 현재 화면에서 이어갈 행동 표시
        } // 보드 잠금 안내 끝

        private RoomData ConnectedRoom(int slot) // 고정 방향으로 연결된 다음 방 조회
        { // 방향 슬롯과 실제 방 연결 시작
            var direction = MoveDirections[slot]; // 왼쪽·위·오른쪽·아래 순서에 대응하는 좌표
            return Stage?.Rooms.GetConnectedRoomInDirection(direction.X, direction.Y); // 해당 위치의 실제 연결만 반환
        } // 방향 슬롯과 실제 방 연결 끝

        private void RenderDirections() // 현재 방에 연결된 이동 버튼 갱신
        { // 탐험 이동 표시 시작
            for (var i = 0; i < roomButtons.Length; i++) // 네 방향의 고정 버튼 자리 반복
            { // 연결된 방향의 표시 시작
                roomButtons[i].gameObject.SetActive(ConnectedRoom(i) != null); // 연결된 화살표만 표시하고 방 유형은 숨김
            } // 연결된 방향의 표시 끝
        } // 탐험 이동 표시 끝

        private void Move(int slot) // 누른 방향의 유효한 방으로 이동
        { // 이동 버튼 처리 시작
            var destination = ConnectedRoom(slot); // 고정 방향에 대응하는 실제 방
            if (destination == null || !Stage.TryMoveTo(destination.roomId)) return; // 연결된 방을 정상 상태에서만 열기
            GameServices.Audio.PlayCue(GameSound.Ui); // 정상 이동의 메뉴 확인음
            tutorial.Record(TutorialAction.Move); // 실제로 성공한 이동 조작의 튜토리얼 기록
        } // 이동 버튼 처리 끝

        private void ChangeShop(int? slot) // 구매 또는 갱신 요청의 저장 처리
        { // 상점 요청 시작
            if (Stage?.State != GameplayStateType.Shop) return; // 상점 외부의 입력 제외
            try // 거래에 따라 한 번의 정상 체크포인트 기록
            { // 실제 거래 시작
                var persist = (Action<SessionData>)GameServices.Save.SaveCheckpoint; // 도전 세션의 공통 저장 경계
                var committed = slot.HasValue ? Stage.TryBuyShopOffer(slot.Value, stageMaxHp, persist) : Stage.TryRefreshShop(persist); // 구매 또는 갱신 처리
                if (committed) checkpointFailed = false; // 정상 거래의 기존 저장 오류 표시 해제
                Render(Stage.State); // 진열이나 구매 후의 탐험 화면 갱신
            } // 실제 거래 끝
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) // 거래 저장 실패의 화면 처리
            { // 실패 처리 시작
                checkpointFailed = true; // 이전 저장을 유지한 상태의 피드백
                Render(Stage.State); // 원복한 진열과 재화 다시 표시
                shopStatus.text = "저장에 실패했습니다. 다시 시도하세요."; // 복구 가능한 거래 실패 안내
            } // 실패 처리 끝
        } // 상점 요청 끝

        private void RenderShop() // 상점에 들어오거나 거래 후 진열 갱신
        { // 진열 표시 시작
            var shop = Stage.CurrentShop; // 해당 방의 저장된 진열
            shopRefresh.interactable = ShopRules.CanRefresh(Stage.Session, shop); // 비용과 사용 이력을 확인한 버튼 상태
            shopStatus.text = shop?.refreshUsed == true ? "갱신 사용 완료" : "RunCurrency로 상품을 구매할 수 있습니다."; // 현재 방의 갱신 안내
            for (var index = 0; index < shopOffers.Length; index++) // 네 가지 상품의 실제 상태 표시
            { // 개별 상품 표시 시작
                var offer = shop?.offers.Count > index ? shop.offers[index] : null; // 이전 저장에 비어 있는 자리도 처리
                var product = ShopRules.GetProduct(offer?.itemId); // 가격과 함께 표시할 이름 및 효과
                var button = shopOffers[index]; // 현재 상품의 구매 버튼
                button.GetComponentInChildren<TMP_Text>().text = product.Id == null ? "상품 없음" // 잘못된 저장 키의 비활성 자리
                    : $"{product.Title}\n{product.Detail}\n{(offer.purchased ? "판매 완료" : $"{offer.price} RunCurrency")}"; // 가격 또는 판매 완료 표시
                button.interactable = ShopRules.CanBuy(Stage.Session, offer, stageMaxHp); // 구매 제한과 잔액을 실제 버튼에 반영
            } // 개별 상품 표시 끝
        } // 진열 표시 끝

        private void CommitInteraction(Func<bool> commit) // 방별 상호작용의 저장과 화면 전환
        { // 방 상호작용 처리 시작
            if (Stage == null) return; // 활성 도전 없이 누른 요청 제외
            try // 방에서 선택한 행동을 한 번에 저장
            { // 방 결과 저장 시작
                if (commit()) // 정상 저장까지 확인한 상호작용
                { // 성공한 패널 조작 처리 시작
                    checkpointFailed = false; // 확정한 방 상호작용의 이전 오류 해제
                    GameServices.Audio.PlayCue(GameSound.Ui); // 정상 선택의 UI 효과음
                } // 성공한 패널 조작 처리 끝
            } // 방 결과 저장 끝
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) // 재시도가 가능한 파일 저장 실패
            { // 저장 오류 처리 시작
                checkpointFailed = true; // 현재 패널 유지와 헤더의 오류 안내
                Debug.LogWarning($"방 진행 저장 실패 · {error.Message}"); // 검증 로그에 저장 실패 원인 표시
            } // 저장 오류 처리 끝
            Render(Stage.State); // 저장 결과에 맞는 현 상태 표시
        } // 방 상호작용 처리 끝

        private void RenderEvent() // 사건 설정과 현재 세션에 맞춘 선택 표시
        { // 이벤트 패널 표기 시작
            var data = Stage.CurrentEvent; // 방에서 참조한 이벤트 설정
            var choices = data?.Choices; // 화면에 연결할 선택지 모음
            eventTitle.text = data?.Title ?? "이벤트"; // 사건 이름 또는 기본 화면 이름
            eventDescription.text = data?.Description ?? "이 방에서 더 할 수 있는 일이 없습니다."; // 원본이 빠진 이전 저장의 복귀 안내
            for (var index = 0; index < eventOptions.Length; index++) // 설정과 화면의 버튼 연결
            { // 선택지 표기 시작
                var button = eventOptions[index]; // 표시할 선택 위치
                var choice = choices?.Count > index ? choices[index] : null; // 위치와 일치하는 사건 선택지
                var fallback = index == 0 && (choices == null || choices.Count == 0); // 빈 사건에서 이동할 단일 선택
                button.gameObject.SetActive(choice != null || fallback); // 설정된 선택지만 표시
                if (choice == null && !fallback) continue; // 비어 있는 버튼 처리 생략
                button.GetComponentInChildren<TMP_Text>().text = choice == null ? "계속" : $"{choice.Label}\n{choice.Outcome}"; // 행동 이름과 결과 안내
                button.interactable = fallback || StageManager.CanChooseEvent(Stage.Session, choice, stageMaxHp); // 체력과 재화 조건의 실제 클릭 제한
            } // 선택지 표기 끝
        } // 이벤트 패널 표기 끝

        private void RenderStory() // 현재 이야기와 페이지를 실제 패널에 표시
        { // 스토리 표시 시작
            var data = Stage.CurrentStory; // 방에 배치된 이야기 원본
            var count = data?.Pages.Count ?? 0; // 이어서 읽을 수 있는 페이지 수
            var page = Mathf.Clamp(Stage.Rooms.Current.storyPage, 0, Math.Max(0, count - 1)); // 이전 저장이 가리키는 표시 페이지
            storyTitle.text = count > 0 ? $"{data.Title} · {page + 1}/{count}" : "스토리"; // 장면 이름과 읽고 있는 위치
            storyText.text = count > 0 ? data.Pages[page] : "이 방의 이야기가 끝났습니다."; // 실제 대사 또는 누락 원본의 종료 안내
            storyIllustration.sprite = data?.Illustration; // 원본에서 지정한 장면 삽화
            storyIllustration.enabled = storyIllustration.sprite != null; // 이미지가 없는 장면에 불필요한 영역 표시 방지
            storyNext.GetComponentInChildren<TMP_Text>().text = page < count - 1 ? "다음" : "계속"; // 다음 대사와 탐험 복귀의 구분
        } // 스토리 표시 끝

        private static int PanelIndex(GameplayStateType state) => state switch // 공통 Gameplay 상태의 표시 패널
        { // 단계별 패널 색인 시작
            GameplayStateType.Battle or GameplayStateType.Boss => 1, // 일반·보스 전투 공통 패널
            GameplayStateType.Reward => 2, // 보상 확인 패널
            GameplayStateType.Defeat => 3, // 패배 재도전 패널
            GameplayStateType.Cleared => 4, // 스테이지 완료 패널
            GameplayStateType.Shop => 5, // 스테이지 내 상품 및 갱신 조작
            GameplayStateType.Event => 6, // 사건 설명과 선택지
            GameplayStateType.Recovery => 7, // 체력 회복과 확인
            GameplayStateType.Story => 8, // 스토리 장면과 대화
            _ => 0 // 이동 패널과 추후 확장할 방 유형
        }; // 단계별 패널 색인 끝

        private static string RoomLabel(RoomType type) => type switch // 진입한 현재 방의 종류 이름
        { // 탐험 방 이름 시작
            RoomType.Battle => "전투", // 일반 전투 방
            RoomType.EliteBattle => "정예", // 정예 전투 방
            RoomType.Boss => "보스", // 챕터 보스 방
            RoomType.Shop => "상점", // 상품 방
            RoomType.Recovery => "회복", // 체력 회복 방
            RoomType.Event => "이벤트", // 선택지 이벤트 방
            RoomType.Reward => "보상", // 보상 방
            RoomType.Story => "스토리", // 이야기 방
            _ => "빈 방" // 입구와 클리어한 전투 방
        }; // 탐험 방 이름 끝

        private static void ReturnToMainHub() => GameServices.Scenes.Load(SceneNames.MainHub); // 기존 SceneFlow를 통한 허브 복귀
    } // Gameplay 화면 끝
} // 화면 영역 끝

using System; // 현재 챕터 표시의 하한
using System.Linq; // 보유 캐릭터와 스테이지 진행 수 집계
using ProjectP.Core; // 전역 진행 데이터와 정식 씬 이동
using ProjectP.Data; // 편성 슬롯과 저장 데이터
using ProjectP.Gameplay.Stage; // 새로운 스테이지 세션 준비
using ProjectP.UI; // 공통 설정 화면
using TMPro; // 스테이지 입장 결과 문구
using UnityEngine; // 실제 MainHub 컴포넌트
using UnityEngine.UI; // 스테이지 입장 버튼

namespace ProjectP.MainHub // 메인 허브 화면 영역
{ // 메인 허브 시작
    public enum MainHubPanel // 같은 MainHub 씬의 페이지 영역
    { // 허브 메뉴 시작
        Home, // 진행 표시와 재개 버튼
        Characters, // 보유 캐릭터 관리
        Growth, // 영구 재화와 성장
        Formation, // 전투용 파티 편성
        Stages // 스테이지 선택
    } // 허브 메뉴 끝

    public sealed class MainHubScreen : MonoBehaviour // 프로토타입의 정식 허브 진입 화면
    { // 허브 화면 시작
        [SerializeField] private string prototypeStageId = "STAGE_PROTO_01"; // 첫 플레이 검증용 스테이지
        [SerializeField] private Button startPrototype; // 대표 파티의 스테이지 입장 버튼
        [SerializeField] private Button returnTitle; // 타이틀로 돌아가는 버튼
        [SerializeField] private Button settingsButton; // 기존 공통 설정 열기 버튼
        [SerializeField] private SettingsPanel settings; // 공통 볼륨 설정 패널
        [SerializeField] private TMP_Text status; // 필요한 입장 안내와 실패 사유
        [SerializeField] private GameObject[] panels; // 같은 씬에서 바꾸는 허브 패널
        [SerializeField] private Button[] navigation; // 각 패널의 메뉴 버튼
        [SerializeField] private Button resume; // 홈에서 이전 도전을 이어하는 버튼
        [SerializeField] private Button selectStage; // 홈에서 정식 선택 패널로 이동
        [SerializeField] private TMP_Text chapter; // 진행 중인 챕터
        [SerializeField] private TMP_Text stageProgress; // 등록한 스테이지와 클리어 수
        [SerializeField] private TMP_Text rosterProgress; // 현재 보유 캐릭터와 전체 등록 수
        [SerializeField] private TMP_Text growthCurrency; // 공용 영구 성장 재화
        [SerializeField] private TMP_Text growthOverview; // 성장 패널의 실제 보유 재화
        [SerializeField] private TMP_Text prototypeParty; // 다음 도전에 적용할 확정 편성
        [SerializeField] private StageSelectPanel stageSelection; // 정식 선택 화면과 프로토타입 바로 가기

        private void Start() // 허브의 실제 플레이 시작 조작 연결
        { // 허브 조작 초기화 시작
            startPrototype.onClick.AddListener(OpenPrototype); // 같은 입장 확인 경로로 프로토타입 선택
            returnTitle.onClick.AddListener(() => GameServices.Scenes.Load(SceneNames.Title)); // 공통 SceneFlow로 타이틀 이동
            settingsButton.onClick.AddListener(settings.Open); // 공통 볼륨 설정 열기
            selectStage.onClick.AddListener(() => ShowPanel(MainHubPanel.Stages)); // 홈의 스테이지 선택 진입
            resume.onClick.AddListener(Resume); // 중단한 실제 스테이지 상태를 이어받기
            for (var i = 0; i < navigation.Length; i++) // 화면마다 지정한 메뉴 버튼 연결
            { // 허브 메뉴 입력 연결 시작
                var panel = (MainHubPanel)i; // 이 버튼이 표시할 허브 패널
                navigation[i].onClick.AddListener(() => ShowPanel(panel)); // 현재 MainHub 씬을 유지한 메뉴 전환
            } // 허브 메뉴 입력 연결 끝
            ShowPanel(MainHubPanel.Home); // 타이틀에서 돌아온 첫 화면
        } // 허브 조작 초기화 끝

        public void ShowPanel(MainHubPanel panel) // 같은 허브에서 현재 내비게이션과 표시 화면 변경
        { // 허브 패널 전환 시작
            var selected = (int)panel; // 활성화할 메뉴 순번
            for (var i = 0; i < panels.Length; i++) // 다섯 패널과 왼쪽 메뉴 표시 갱신
            { // 개별 패널 표시 시작
                panels[i].SetActive(i == selected); // 현재 선택한 패널만 화면에 유지
                navigation[i].interactable = i != selected; // 선택된 메뉴의 중복 클릭 방지
            } // 개별 패널 표시 끝
            RefreshProgress(); // 실제 영구 성장과 스테이지 진행도 갱신
        } // 허브 패널 전환 끝

        internal void RefreshProgress() // 완료한 스테이지와 영구 재화 표시
        { // 프로필과 진행 안내 시작
            var save = GameServices.Save.Data; // 진행도와 성장 재화의 실제 저장 데이터
            var database = GameServices.Data.Database; // 등록된 캐릭터와 스테이지 확인
            var cleared = database.Stages.Count(stage => stage != null && save.clearedStageIds?.Contains(stage.Id) == true); // 등록된 스테이지 중 완료 수
            var owned = database.Characters.Count(character => character != null && save.unlockedCharacterIds?.Contains(character.Id) == true); // 현재 보유 캐릭터 수
            chapter.text = $"챕터 {Math.Max(1, save.currentChapter)}"; // 초기 챕터의 화면 표기
            stageProgress.text = $"스테이지 클리어 {cleared} / {database.Stages.Count}"; // 실제 진행도 요약
            rosterProgress.text = $"보유 캐릭터 {owned} / {database.Characters.Count}"; // 플레이어 보유 목록 요약
            growthCurrency.text = $"GrowthCurrency {save.permanentCurrency}"; // 공용 영구 재화 잔액
            growthOverview.text = growthCurrency.text; // 성장 화면에 같은 현재 잔액 표시
            prototypeParty.text = string.Join(" · ", PartyFormation.ReadSavedChoices(save)); // 확정 편성 또는 초기 대표 파티
            resume.interactable = CanResume(save); // 이어갈 유효한 스테이지가 있을 때만 버튼 활성
        } // 프로필과 진행 안내 끝

        private static bool CanResume(SaveData save) // 저장 데이터로 이어하기 버튼 상태 결정
        { // 이어하기 세션 확인 시작
            var session = save.suspendedSession; // 마지막으로 보관한 스테이지 세션
            return save.hasSuspendedSession && session?.party?.main != null && !session.stageRewardSettled // 실제 중단 세션과 메인 편성 확인
                && session.party.passives?.Count == PartyFormation.PassiveSlotCount && GameServices.Data.Database.GetStage(session.stageId) != null; // 등록된 스테이지와 유효한 편성 슬롯
        } // 이어하기 세션 확인 끝

        private void Resume() // 저장한 스테이지의 세션 사본으로 다시 입장
        { // 중단한 도전으로 이동 시작
            var save = GameServices.Save; // 마지막 확정 세션의 저장 데이터
            if (!CanResume(save.Data) || GameServices.Scenes.IsLoading) return; // 중복 요청 또는 무효한 재개 데이터 제외
            if (!Launch(save.CopyForUpdate().suspendedSession, false, out var feedback)) status.text = feedback; // 확정 저장 사본으로 현재 도전 재개
        } // 중단한 도전으로 이동 끝

        private void OpenPrototype() // 기존 바로 가기로 프로토타입의 정식 입장 확인 열기
        { // 프로토타입 선택 시작
            ShowPanel(MainHubPanel.Stages); // 정식 스테이지 선택 패널 전환
            stageSelection.ReviewStage(prototypeStageId); // 해당 스테이지와 확정 파티 확인
        } // 프로토타입 선택 끝

        public bool TryStartStage(string stageId, out string feedback) // 선택한 스테이지를 실제 Gameplay로 시작
        { // 정식 스테이지 시작 요청
            var save = GameServices.Save.Data; // 실제 보유 캐릭터와 스킬 성장
            var database = GameServices.Data.Database; // 카탈로그에 등록한 스테이지 원본
            if (!StageEntry.TryCreate(database, save, stageId, out var session, out feedback)) return false; // 스테이지와 편성을 검증한 다음 새 세션 생성
            return Launch(session, true, out feedback); // 새 도전을 저장하고 정식 Gameplay로 전달
        } // 정식 스테이지 시작 요청 끝

        private bool Launch(SessionData session, bool saveNewRun, out string feedback) // 새 도전과 이어하기의 공통 씬 입장 처리
        { // 스테이지 전환 요청 시작
            if (StageEntry.TryEnter(session, saveNewRun, out feedback)) // 세션 전달과 03_Gameplay 로딩 성공 확인
            { // 스테이지 전환 시작 화면
                startPrototype.interactable = false; // 같은 스테이지 진입 중복 클릭 방지
                resume.interactable = false; // 보관한 스테이지의 중복 요청 방지
                returnTitle.interactable = false; // 같은 프레임의 두 씬 요청 충돌 방지
                status.text = "스테이지 준비 중"; // 실제 씬 전환이 끝날 때까지 표시
                return true; // 신설 또는 중단 도전의 씬 전환 시작
            } // 스테이지 전환 시작 화면 끝
            return false; // 전환을 시작하지 못한 입력의 결과
        } // 스테이지 전환 요청 끝
    } // 허브 화면 끝
} // 메인 허브 끝

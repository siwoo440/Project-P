using ProjectP.Core; // 씬 사이 세션 전달과 MainHub 복귀
using ProjectP.Data; // 공통 HUD에 반영할 스테이지 상태
using ProjectP.UI; // 기존 볼륨 설정 패널
using TMPro; // 상단 정보와 메인 체력 텍스트
using UnityEngine; // 실제 Gameplay 씬 컴포넌트와 상태 패널
using UnityEngine.UI; // 상태별 이동과 설정 버튼

namespace ProjectP.Gameplay.Stage // Gameplay 공통 화면 영역
{ // 화면 영역 시작
    public sealed class GameplayUIController : MonoBehaviour // 같은 씬 안에서 상태 패널만 바꾸는 뷰
    { // Gameplay 화면 시작
        [SerializeField] private TMP_Text objective; // 좌상단 현재 상태와 방 정보
        [SerializeField] private TMP_Text health; // 좌하단 메인 캐릭터와 체력
        [SerializeField] private TMP_Text[] skills; // 오른쪽 대표 스킬 슬롯 네 개
        [SerializeField] private GameObject[] statePanels; // 이동·전투·보상·패배·완료 패널
        [SerializeField] private GameObject noSessionPanel; // 직접 씬을 열었을 때의 진입 안내
        [SerializeField] private Button continueReward; // 보상 확인 이후 이동 버튼
        [SerializeField] private Button retry; // 같은 방 전투 재도전 버튼
        [SerializeField] private Button clearedReturn; // 스테이지 완료 후 MainHub 복귀
        [SerializeField] private Button missingReturn; // 세션이 없을 때 MainHub 복귀
        [SerializeField] private Button settingsButton; // 공통 설정 열기 버튼
        [SerializeField] private SettingsPanel settings; // 타이틀과 같은 볼륨 설정 창

        public StageManager Stage { get; private set; } // 현재 씬에서만 소유할 스테이지 상태 관리자

        private void Start() // Boot 완료 후 전달 슬롯에서 세션 꺼내기
        { // Gameplay 씬 초기화 시작
            var session = GameServices.Game.TakePendingSession(); // MainHub가 넘긴 세션을 한 번만 수신
            if (session != null) // 진입할 스테이지가 준비된 경우
            { // 스테이지 시작 준비
                Stage = new StageManager(session); // 전달받은 세션으로 공통 상태 구성
                Stage.StateChanged += Render; // 상태 전환 시 필요한 패널만 바꾸기
                Render(Stage.State); // 저장된 진행의 첫 화면 표시
            } // 스테이지 시작 준비 끝
            else Render(GameplayState.Exploration); // 직접 진입에서 세션 안내 표시

            continueReward.onClick.AddListener(() => Stage?.TryContinueExploration()); // 확인한 보상에서 탐험 재개
            retry.onClick.AddListener(() => Stage?.TryRetryBattle()); // 현재 방의 전투 상태에 재진입
            clearedReturn.onClick.AddListener(ReturnToMainHub); // 완료 화면에서 허브로 돌아가기
            missingReturn.onClick.AddListener(ReturnToMainHub); // 진입 정보가 없을 경우 허브로 돌아가기
            settingsButton.onClick.AddListener(settings.Open); // 공통 볼륨 설정 패널 표시
        } // Gameplay 씬 초기화 끝

        private void OnDestroy() // Gameplay에서 나갈 때 세션 이벤트 정리
        { // 씬 종료 처리 시작
            if (Stage != null) Stage.StateChanged -= Render; // 파괴된 HUD의 콜백 해제
        } // 씬 종료 처리 끝

        private void Render(GameplayState state) // 상황별 패널과 공통 세션 정보 표시
        { // 공통 HUD 갱신 시작
            var session = Stage?.Session; // 실제 진행 중인 스테이지 세션
            var hasStage = session != null; // 유효한 진입 세션 여부
            noSessionPanel.SetActive(!hasStage); // 세션이 없을 때 입장 안내
            for (var i = 0; i < statePanels.Length; i++) statePanels[i].SetActive(hasStage && i == (int)state); // 현재 Gameplay 상태 패널만 표시

            var character = session?.party?.main; // 공통 메인 캐릭터 능력치 사본
            objective.text = hasStage ? $"{session.stageId}  ·  방 {session.currentRoomIndex + 1}" : "스테이지 선택"; // 좌상단 스테이지와 현재 방
            health.text = character == null ? "메인 캐릭터" : $"{character.characterId}  ·  HP {session.mainCurrentHp} / {character.maxHp}"; // 스테이지에 유지할 메인 체력
            for (var i = 0; i < skills.Length; i++) // 네 대표 스킬 슬롯 글자 갱신
            { // 스킬 슬롯 표시 시작
                var passives = session?.party?.passives; // 실제 스테이지의 패시브 편성
                var slot = i == 0 ? character : passives != null && i - 1 < passives.Count ? passives[i - 1] : null; // 메인과 패시브 순서의 자리 찾기
                skills[i].text = slot?.characterId ?? (i == 0 ? "메인 스킬" : $"패시브 스킬 {i}"); // 편성한 캐릭터 또는 빈 슬롯 이름
            } // 스킬 슬롯 표시 끝
        } // 공통 HUD 갱신 끝

        private static void ReturnToMainHub() => GameServices.Scenes.Load(SceneNames.MainHub); // 기존 SceneFlow를 통한 허브 복귀
    } // Gameplay 화면 끝
} // 화면 영역 끝

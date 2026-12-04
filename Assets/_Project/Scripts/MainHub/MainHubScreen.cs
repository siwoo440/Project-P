using ProjectP.Core; // 전역 진행 데이터와 정식 씬 이동
using ProjectP.Gameplay.Stage; // 새로운 스테이지 세션 준비
using ProjectP.UI; // 공통 설정 화면
using TMPro; // 스테이지 입장 결과 문구
using UnityEngine; // 실제 MainHub 컴포넌트
using UnityEngine.UI; // 스테이지 입장 버튼

namespace ProjectP.MainHub // 메인 허브 화면 영역
{ // 메인 허브 시작
    public sealed class MainHubScreen : MonoBehaviour // 프로토타입의 정식 허브 진입 화면
    { // 허브 화면 시작
        private static readonly string[] PrototypePassives = { "CH005", "CH009", "CH013" }; // 첫 플레이 검증에 배치할 대표 패시브

        [SerializeField] private string prototypeStageId = "STAGE_PROTO_01"; // 첫 플레이 검증용 스테이지
        [SerializeField] private Button startPrototype; // 대표 파티의 스테이지 입장 버튼
        [SerializeField] private Button returnTitle; // 타이틀로 돌아가는 버튼
        [SerializeField] private Button settingsButton; // 기존 공통 설정 열기 버튼
        [SerializeField] private SettingsPanel settings; // 공통 볼륨 설정 패널
        [SerializeField] private TMP_Text status; // 필요한 입장 안내와 실패 사유

        private void Start() // 허브의 실제 플레이 시작 조작 연결
        { // 허브 조작 초기화 시작
            startPrototype.onClick.AddListener(EnterPrototype); // 대표 편성으로 입장 요청
            returnTitle.onClick.AddListener(() => GameServices.Scenes.Load(SceneNames.Title)); // 공통 SceneFlow로 타이틀 이동
            settingsButton.onClick.AddListener(settings.Open); // 공통 볼륨 설정 열기
        } // 허브 조작 초기화 끝

        private void EnterPrototype() // 프로토타입 스테이지의 실제 입장 처리
        { // 대표 파티 입장 시작
            if (GameServices.Scenes.IsLoading) return; // 이미 진행 중인 씬 전환 중복 방지
            var save = GameServices.Save.Data; // 실제 보유 캐릭터와 스킬 성장
            var database = GameServices.Data.Database; // 카탈로그에 등록한 스테이지 원본
            if (!StageEntry.TryCreate(database, save, prototypeStageId, "CH001", PrototypePassives, out var session, out var feedback)) // 실제 보유 편성으로 첫 스테이지 생성
            { // 대표 파티 입장 실패 시작
                status.text = feedback; // 다음 조치를 확인할 실패 원인 안내
                return; // 유효한 스테이지 생성 전에는 허브 유지
            } // 대표 파티 입장 실패 끝

            if (StageEntry.TryEnter(session)) // 세션 전달과 03_Gameplay 로딩 성공 확인
            { // 스테이지 전환 시작 화면
                startPrototype.interactable = false; // 같은 스테이지 진입 중복 클릭 방지
                returnTitle.interactable = false; // 같은 프레임의 두 씬 요청 충돌 방지
                status.text = "스테이지 준비 중"; // 실제 씬 전환이 끝날 때까지 표시
            } // 스테이지 전환 시작 화면 끝
        } // 대표 파티 입장 끝
    } // 허브 화면 끝
} // 메인 허브 끝

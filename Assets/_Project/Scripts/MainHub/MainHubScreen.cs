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
        [SerializeField] private Button changeFormation; // 홈의 현재 파티에서 편성 화면으로 이동
        [SerializeField] private TMP_Text planetProgress; // 행성별 도전의 전체 클리어 수
        [SerializeField] private TMP_Text rosterProgress; // 현재 보유 캐릭터와 전체 등록 수
        [SerializeField] private TMP_Text growthOverview; // 성장 패널의 실제 보유 재화
        [SerializeField] private TMP_Text prototypeParty; // 다음 도전에 적용할 확정 편성
        [SerializeField] private TMP_Text suspendedInfo; // 이어서 도전할 스테이지와 방 표시
        [SerializeField] private Image suspendedArtwork; // 중단한 스테이지의 전투 배경
        [SerializeField] private Image[] partyPortraits; // 메인과 패시브 세 자리의 초상화
        [SerializeField] private TMP_Text[] partyLabels; // 실제 파티 캐릭터의 역할과 레벨
        [SerializeField] private StageSelectPanel stageSelection; // 정식 선택 화면과 프로토타입 바로 가기
        [SerializeField] private FirstPlayCoach firstPlayCoach; // 우주선에서 시작하는 리아의 조작 안내
        private MainHubPanel activePanel; // 첫 플레이 안내에서 확인할 실제 허브 메뉴
        private RectTransform[] firstPlayParty; // 첫 인사에서 차례로 보여 줄 편성 카드

        private void Start() // 허브의 실제 플레이 시작 조작 연결
        { // 허브 조작 초기화 시작
            firstPlayParty = partyPortraits?.Select(portrait => (RectTransform)portrait.transform.parent.parent).ToArray(); // 초상에서 메인·패시브 실제 카드 위치 조회
            startPrototype.onClick.AddListener(OpenPrototype); // 같은 입장 확인 경로로 프로토타입 선택
            returnTitle.onClick.AddListener(() => GameServices.Scenes.Load(SceneNames.Title)); // 공통 SceneFlow로 타이틀 이동
            settingsButton.onClick.AddListener(settings.Open); // 공통 볼륨 설정 열기
            selectStage.onClick.AddListener(() => ShowPanel(MainHubPanel.Stages)); // 홈의 스테이지 선택 진입
            if (changeFormation != null) changeFormation.onClick.AddListener(() => ShowPanel(MainHubPanel.Formation)); // 현재 파티의 편성 변경 버튼 연결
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
            activePanel = panel; // 현재 화면의 실제 조작 대상을 추적
            if (panel == MainHubPanel.Growth && FirstPlayProgress.Has(FirstPlayStep.Settlement)) FirstPlayProgress.Record(FirstPlayStep.Growth); // 첫 정산 이후 성장 화면을 열었을 때만 완료
            var selected = (int)panel; // 활성화할 메뉴 순번
            for (var i = 0; i < panels.Length; i++) // 다섯 패널과 왼쪽 메뉴 표시 갱신
            { // 개별 패널 표시 시작
                panels[i].SetActive(i == selected); // 현재 선택한 패널만 화면에 유지
                navigation[i].interactable = i != selected; // 선택된 메뉴의 중복 클릭 방지
            } // 개별 패널 표시 끝
            RefreshProgress(); // 실제 영구 성장과 스테이지 진행도 갱신
        } // 허브 패널 전환 끝

        private void LateUpdate() // 화면 전환과 목록 배치 이후 리아의 현재 안내 표시
        { // 허브 안내 갱신 시작
            if (firstPlayCoach == null) return; // 기존 씬에서 안내 연결이 없을 때의 호환 처리
            firstPlayCoach.OfferResume(); // 건너뛴 안내를 열 수 있는 허브 진입점 갱신
            if (!firstPlayCoach.CanShow || settings.gameObject.activeSelf || GameServices.Scenes.IsLoading) // 모달 또는 씬 전환 중에는 안내 숨김
            { // 안내 표시 중단 시작
                firstPlayCoach.Hide(); // 기존 안내 강조 제거
                return; // 더 이상 대상 버튼을 찾지 않고 종료
            } // 안내 표시 중단 끝
            if (activePanel == MainHubPanel.Home && !FirstPlayProgress.Has(FirstPlayStep.Welcome) && !FirstPlayProgress.Has(FirstPlayStep.Enter)) // 첫 입장 이전에만 우주선 첫 인사 표시
            { // 첫 인사 표시 시작
                firstPlayCoach.Show(FirstPlayLesson.Welcome, tour: firstPlayParty); // 메인과 패시브를 소개하며 첫 인사 표시
                return; // 다음 조작 안내는 인사가 끝난 뒤 표시
            } // 첫 인사 표시 끝
            if (!FirstPlayProgress.Has(FirstPlayStep.Enter)) // 첫 Gameplay 입장 전의 조작 안내
            { // 행성과 스테이지 선택 안내 시작
                var selecting = activePanel == MainHubPanel.Stages; // 정식 행성 또는 스테이지 목록의 활성 여부
                var target = selecting ? stageSelection.FirstPlayTarget : activePanel == MainHubPanel.Home ? selectStage : navigation[(int)MainHubPanel.Stages]; // 실제로 누를 화면상의 다음 버튼
                var lesson = selecting && !stageSelection.IsPlanetGateway ? FirstPlayLesson.Enter : FirstPlayLesson.Planet; // 행성 선택과 편성 확인 문구 구분
                firstPlayCoach.Show(lesson, target == null ? null : (RectTransform)target.transform, context: selecting ? stageSelection.FirstPlayContext : null); // 목록·상세·편성 확인 위치를 화면에 맞춰 소개
                return; // 정산 이후 안내와 겹치지 않도록 종료
            } // 행성과 스테이지 선택 안내 끝
            if (FirstPlayProgress.Has(FirstPlayStep.Settlement) && !FirstPlayProgress.Has(FirstPlayStep.Growth)) // 정산한 뒤 허브로 돌아온 첫 성장 안내
            { // 성장 안내 시작
                firstPlayCoach.Show(FirstPlayLesson.Growth, (RectTransform)navigation[(int)MainHubPanel.Growth].transform); // 성장 메뉴의 현재 실제 위치
                return; // 성장 탭 조작을 맡기고 다음 프레임까지 대기
            } // 성장 안내 끝
            firstPlayCoach.Hide(); // 아직 안내할 정산 단계가 없는 허브에서 말풍선 숨김
        } // 허브 안내 갱신 끝

        internal void RefreshProgress() // 완료한 스테이지와 영구 재화 표시
        { // 프로필과 진행 안내 시작
            var save = GameServices.Save.Data; // 진행도와 성장 재화의 실제 저장 데이터
            var database = GameServices.Data.Database; // 등록된 캐릭터와 스테이지 확인
            var owned = database.Characters.Count(character => character != null && save.unlockedCharacterIds?.Contains(character.Id) == true); // 현재 보유 캐릭터 수
            rosterProgress.text = $"보유 캐릭터 {owned} / {database.Characters.Count}"; // 플레이어 보유 목록 요약
            growthOverview.text = $"성장 재화 {save.permanentCurrency}"; // 성장 화면에서 확인하는 현재 잔액
            var savedParty = PartyFormation.ReadSavedChoices(save); // 확정 편성 또는 초기 대표 파티
            if (prototypeParty != null) prototypeParty.text = string.Join(" · ", savedParty); // 기존 씬의 텍스트형 편성 표시
            if (planetProgress != null) // 홈에서 행성 진행 집계 자료 표시
            { // 행성 클리어 집계 시작
                var stages = database.Planets.Where(planet => planet != null).SelectMany(planet => planet.Stages); // 등록된 행성의 전체 스테이지
                planetProgress.text = $"행성 스테이지 클리어 {stages.Count(stage => save.clearedStageIds?.Contains(stage.Id) == true)} / {stages.Count()}"; // 저장된 행성 도전 완료 수
            } // 행성 클리어 집계 끝
            RefreshHomeParty(database, save, savedParty); // 홈의 현재 파티 카드에 실제 초상화와 레벨 반영
            RefreshSuspendedRun(database, save); // 홈의 이어하기와 중단된 도전 표시
        } // 프로필과 진행 안내 끝

        private void RefreshHomeParty(GameDatabase database, SaveData save, string[] savedParty) // 현재 파티 네 자리의 표시 갱신
        { // 파티 카드 표시 시작
            if (partyPortraits == null || partyLabels == null) return; // 초상 카드가 없는 이전 씬 지원
            for (var index = 0; index < partyPortraits.Length; index++) // 기존 편성의 메인과 패시브 순서 유지
            { // 현재 편성 카드 표시 시작
                var character = database.GetCharacter(savedParty[index]); // 저장한 슬롯의 캐릭터 원본
                var role = index == 0 ? "메인" : $"패시브 {index}"; // 슬롯의 실제 전투 역할
                var progress = CharacterProfileService.FindProgress(save, character?.Id); // 저장된 영구 캐릭터 성장
                var owned = CharacterProfileService.IsOwned(save, character); // 보유 여부가 유효한 캐릭터 표시
                var portrait = owned ? character.Portrait ?? database.GetGem(PartyGem(character.Archetype))?.Icon : null; // 초상화나 해당 역할의 유형 그림
                StageSelectPanel.SetArtwork(partyPortraits[index], portrait); // 현재 편성의 시각 표시
                var name = owned ? database.GetUiText(character.NameTextKey) : string.Empty; // 번역이 등록된 실제 이름 확인
                var displayName = owned && name != character.NameTextKey && !string.IsNullOrWhiteSpace(name) ? $"{name}\n" : string.Empty; // 미등록 번역 키의 화면 노출 방지
                partyLabels[index].text = owned ? $"{role}\n{displayName}Lv. {progress?.level ?? 1}" : $"{role}\n미편성"; // 역할과 읽을 수 있는 이름 및 현재 레벨
            } // 현재 편성 카드 표시 끝
        } // 파티 카드 표시 끝

        private static GemType PartyGem(CharacterArchetype type) => type switch // 초상화가 없는 경우의 캐릭터 유형 기호
        { // 유형별 기호 선택 시작
            CharacterArchetype.Physical => GemType.Physical, // 물리형 공격 보석
            CharacterArchetype.Magic => GemType.Magic, // 마법형 공격 보석
            CharacterArchetype.Survival => GemType.Heal, // 생존형 회복 보석
            _ => GemType.Balance // 보드 조작형 균형 보석
        }; // 유형별 기호 선택 끝

        private void RefreshSuspendedRun(GameDatabase database, SaveData save) // 홈의 중단된 도전과 이어하기 갱신
        { // 중단된 도전 표시 시작
            var canResume = CanResume(save); // 실제로 이어갈 유효한 스테이지 확인
            resume.interactable = canResume; // 이어갈 유효한 스테이지가 있을 때만 버튼 활성
            if (suspendedInfo == null) return; // 도전 미리보기가 없는 이전 씬 지원
            var session = canResume ? save.suspendedSession : null; // 유효한 중단 세션만 미리보기
            var stage = database.GetStage(session?.stageId); // 캠페인과 행성에서 중단한 동일한 스테이지 조회
            StageSelectPanel.SetArtwork(suspendedArtwork, stage?.BattleBackground); // 현재 도전의 실제 배경 미리보기
            var planet = stage?.IsPlanetStage == true ? database.Planets.FirstOrDefault(item => item?.Id == stage.PlanetId) : null; // 저장한 행성 도전의 지역 이름
            var prefix = planet == null ? string.Empty : $"{planet.DisplayName} · "; // 행성 스테이지 번호의 위치 문구
            suspendedInfo.text = stage == null ? "중단된 도전 없음" : $"{prefix}{StageSelectPanel.StageName(stage)}\n방 {session.currentRoomIndex + 1} / {session.map?.rooms?.Count ?? 0}"; // 기존 세션의 위치와 전체 방 수
        } // 중단된 도전 표시 끝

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

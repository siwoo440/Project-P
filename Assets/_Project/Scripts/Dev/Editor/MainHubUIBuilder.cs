using ProjectP.MainHub; // 실제 허브의 입장과 설정 동작
using TMPro; // 허브 이름과 스테이지 안내
using UnityEditor; // 에디터 조립 메뉴
using UnityEngine; // Unity 화면 위치와 색
using UnityEngine.UI; // 스테이지 진입과 타이틀 버튼

namespace ProjectP.EditorTools // 정식 MainHub 화면 조립
{ // MainHub 조립 영역 시작
    internal static class MainHubUIBuilder // 정식 허브 홈과 공통 내비게이션 조립
    { // 허브 조립 시작
        private const string ScenePath = "Assets/_Project/Scenes/02_MainHub.unity"; // 기존 정식 허브 씬 경로
        private const string RootName = "[MainHubUI]"; // 재조립에서 교체할 허브 화면 루트

        [MenuItem("Project P/Rebuild/02_MainHub UI")] // 에디터의 독립 허브 조립 메뉴
        public static void Rebuild() => Build(UIFactory.Load()); // 배치와 수동 조립의 공통 진입점

        public static void Build(UIFactory ui) // 02_MainHub의 홈과 내부 패널을 연결
        { // 허브 씬 조립 시작
            var scene = UIFactory.OpenScene(ScenePath); // 기존 씬의 카메라와 조명을 유지
            UIFactory.RemoveRoots(scene, RootName); // 이전에 조립한 싱글 UI 교체
            UIFactory.CreateEventSystem(); // 실제 버튼 조작 입력 연결
            var root = ui.Canvas(RootName); // 기존 공통 해상도 적용
            ui.Background(root.transform); // 정식 프로젝트 배경 적용
            var header = ui.Card("HubHeader", root.transform, new Vector2(1730f, 105f), new Vector2(0f, 431f)); // 타이틀과 재화·설정을 유지하는 공통 상단
            var title = ui.Text("HubTitle", header, "메인 허브", 41f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 현재 씬 이름
            UIFactory.Place(title.rectTransform, new Vector2(460f, 67f), new Vector2(-571f, 0f)); // 상단 왼쪽 메뉴 이름
            var currency = ui.Text("HubGrowthCurrency", header, "", 27f, ui.Theme.accent, FontStyles.Bold); // 모든 패널에 보이는 영구 재화
            UIFactory.Place(currency.rectTransform, new Vector2(376f, 61f), new Vector2(272f, 0f)); // 상단 오른쪽 성장 재화 위치
            var titleReturn = ButtonAt(ui, header, "HubReturnTitle", "타이틀", new Vector2(548f, 0f), 153f, ButtonStyle.Secondary); // 기본 메뉴 복귀
            var options = ButtonAt(ui, header, "HubSettingsButton", "설정", new Vector2(732f, 0f), 153f, ButtonStyle.Secondary); // 공통 설정 열기
            var navigation = BuildNavigation(ui, root.transform); // 왼쪽 내부 패널 내비게이션

            var home = HubPanel(ui, root.transform, "HubHomePanel", "진행 현황"); // 첫 화면 진행 정보
            var chapter = ui.Text("HubChapter", home, "", 55f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 현재 챕터
            UIFactory.Place(chapter.rectTransform, new Vector2(630f, 86f), new Vector2(-291f, 96f)); // 홈 중앙의 큰 진행 정보
            var progress = ui.Text("HubStageProgress", home, "", 32f, ui.Theme.textPrimary, FontStyles.Normal, TextAlignmentOptions.MidlineLeft); // 클리어한 스테이지 수
            UIFactory.Place(progress.rectTransform, new Vector2(625f, 56f), new Vector2(-293f, -2f)); // 챕터 아래에 완료 상태
            var roster = ui.Text("HubRosterProgress", home, "", 28f, ui.Theme.textSecondary, FontStyles.Normal, TextAlignmentOptions.MidlineLeft); // 실제 플레이어의 보유 캐릭터 수
            UIFactory.Place(roster.rectTransform, new Vector2(600f, 58f), new Vector2(-305f, -86f)); // 진행 상태 아래의 보유 정보
            var actions = ui.Card("HubActions", home, new Vector2(430f, 455f), new Vector2(405f, -20f)); // 홈 오른쪽의 스테이지 진입 조작
            var resume = ButtonAt(ui, actions, "HubContinue", "이어하기", new Vector2(0f, 144f), 334f, ButtonStyle.Secondary); // 기존 스테이지 상태로 재입장
            var select = ButtonAt(ui, actions, "HubStageSelect", "스테이지 선택", new Vector2(0f, 65f), 334f, ButtonStyle.Primary); // 정식 선택 패널로 전환
            var entry = ButtonAt(ui, actions, "PrototypeStageStart", "프로토타입 선택", new Vector2(0f, -33f), 334f, ButtonStyle.Secondary); // 정식 입장 확인으로 들어가는 바로 가기
            var party = ui.Text("PrototypeParty", actions, "", 22f, ui.Theme.textSecondary); // 함께 시작할 실제 확정 편성
            UIFactory.Place(party.rectTransform, new Vector2(385f, 49f), new Vector2(0f, -92f)); // 입장 버튼 아래 대표 파티 정보
            var status = ui.Text("StageEntryStatus", actions, "", 22f, ui.Theme.textSecondary); // 실제 전환 상태 또는 실패 사유
            UIFactory.Place(status.rectTransform, new Vector2(375f, 62f), new Vector2(0f, -157f)); // 대표 파티 아래의 입장 피드백

            var characters = HubPanel(ui, root.transform, "HubCharactersPanel", "캐릭터"); // 보유 캐릭터의 관리 화면 영역
            CharacterPanelBuilder.Build(ui, characters); // 게임 데이터로 보유 목록과 상세 화면 구성
            var growth = HubPanel(ui, root.transform, "HubGrowthPanel", "성장"); // 캐릭터 성장 화면 영역
            var overview = ui.Text("HubGrowthOverview", growth, "", 29f, ui.Theme.accent, FontStyles.Bold); // 성장에서 확인할 공용 재화
            UIFactory.Place(overview.rectTransform, new Vector2(455f, 48f), new Vector2(362f, 225f)); // 성장 목록 위의 현재 재화 표시
            var growthPanel = GrowthPanelBuilder.Build(ui, growth); // 마스터리 레벨과 대표 스킬 강화를 실제 저장에 연결
            var formation = HubPanel(ui, root.transform, "HubFormationPanel", "파티 편성"); // 메인과 패시브 편성 접근
            PartyFormationPanelBuilder.Build(ui, formation); // 편성 역할과 보유 캐릭터 후보 연결
            var stages = HubPanel(ui, root.transform, "HubStagesPanel", "스테이지 선택"); // 허브 내부의 스테이지 선택 영역
            var stageSelection = StageSelectPanelBuilder.Build(ui, stages); // 카탈로그와 입장 확인 화면 조립
            var panels = new[] { home.gameObject, characters.gameObject, growth.gameObject, formation.gameObject, stages.gameObject }; // 허브 내비게이션 순서와 일치하는 화면들
            for (var i = 1; i < panels.Length; i++) panels[i].SetActive(false); // 홈 이외의 패널은 처음에 숨김

            var settings = TitleUIBuilder.BuildSettingsPanel(ui, root.transform); // 기존 공통 볼륨 창 재사용
            var screen = root.AddComponent<MainHubScreen>(); // 버튼과 실제 스테이지 진입 동작 연결
            UIFactory.Wire(screen, ("startPrototype", entry), ("returnTitle", titleReturn), ("settingsButton", options), ("settings", settings), ("status", status), // 기존 입장과 진입 조작
                ("resume", resume), ("selectStage", select), ("chapter", chapter), ("stageProgress", progress), ("rosterProgress", roster), // 홈 진행 정보와 스테이지 진입
                ("growthCurrency", currency), ("growthOverview", overview), ("prototypeParty", party), ("stageSelection", stageSelection)); // 영구 재화, 확정 편성과 스테이지 선택
            UIFactory.Wire(stageSelection, ("hub", screen)); // 스테이지 확인에서 공통 씬 입장 사용
            UIFactory.Wire(growthPanel, ("hub", screen)); // 성장 확정 뒤 허브 재화 표시 갱신
            UIFactory.WireArray(screen, "panels", panels); // 같은 씬의 각 내부 패널
            UIFactory.WireArray(screen, "navigation", navigation); // 왼쪽 내비게이션과 패널을 연결
            UIFactory.SetLayerRecursively(root, LayerMask.NameToLayer("UI")); // 버튼과 설정 전체 UI 레이어와 동일하게 적용
            UIFactory.SaveScene(scene); // 빌드에서 사용할 허브 씬 저장
            Debug.Log("[MainHubUIBuilder] 02_MainHub 화면 조립 완료"); // 배치 실행 완료 결과 출력
        } // 허브 씬 조립 끝

        private static Button[] BuildNavigation(UIFactory ui, Transform parent) // 모든 허브 내부 패널 메뉴 구성
        { // 허브 메뉴 배치 시작
            var frame = ui.Card("HubNavigation", parent, new Vector2(308f, 702f), new Vector2(-711f, -30f)); // 왼쪽 메뉴 전용 영역
            var names = new[] { "홈", "캐릭터", "성장", "파티 편성", "스테이지 선택" }; // 각 메뉴 버튼의 표시 이름
            var buttons = new Button[names.Length]; // 내부 페이지마다 실제 버튼 준비
            for (var i = 0; i < buttons.Length; i++) // 세로 메뉴 순서로 버튼 조립
            { // 개별 내부 메뉴 버튼 시작
                var panel = (MainHubPanel)i; // 이 메뉴가 선택할 허브 내부 패널
                buttons[i] = ButtonAt(ui, frame, $"HubNav{panel}", names[i], new Vector2(0f, 242f - 95f * i), 252f, ButtonStyle.Secondary); // 고정 위치의 실제 메뉴
            } // 개별 내부 메뉴 버튼 끝
            return buttons; // 홈 화면을 이동할 공통 메뉴
        } // 허브 메뉴 배치 끝

        private static RectTransform HubPanel(UIFactory ui, Transform parent, string name, string label) // 공통 본문 위치의 내부 패널
        { // 내부 패널 조립 시작
            var panel = ui.Card(name, parent, new Vector2(1355f, 702f), new Vector2(184f, -30f)); // 같은 본문 위치에 사용하는 넓은 패널
            var title = ui.Text("PanelTitle", panel, label, 49f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 현재 내부 화면 제목
            UIFactory.Place(title.rectTransform, new Vector2(890f, 70f), new Vector2(-156f, 254f)); // 패널 공통 제목 위치
            return panel; // 각 패널 콘텐츠를 담을 참조
        } // 내부 패널 조립 끝

        private static Button ButtonAt(UIFactory ui, Transform parent, string name, string label, Vector2 position, float width, ButtonStyle style) // 같은 허브 테마를 쓰는 버튼 배치
        { // 허브 버튼 생성 시작
            var button = ui.Button(name, parent, label, style, 27f); // 기존 버튼 스타일과 한글 글자 적용
            UIFactory.Place(button.GetComponent<RectTransform>(), new Vector2(width, 62f), position); // 버튼마다 지정한 위치와 크기
            return button; // 실제 허브 동작에 사용할 버튼
        } // 허브 버튼 생성 끝
    } // 허브 조립 끝
} // MainHub 조립 영역 끝

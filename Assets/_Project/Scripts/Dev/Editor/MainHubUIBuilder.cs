using ProjectP.Data; // 홈에 표시할 파티의 슬롯 수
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
        private static readonly Color32 PanelColor = new Color32(9, 23, 38, 235); // 우주선 배경 위에 읽히는 남색 화면 카드

        [MenuItem("Project P/Rebuild/02_MainHub UI")] // 에디터의 독립 허브 조립 메뉴
        public static void Rebuild() => Build(UIFactory.Load()); // 배치와 수동 조립의 공통 진입점

        public static void Build(UIFactory ui) // 02_MainHub의 홈과 내부 패널을 연결
        { // 허브 씬 조립 시작
            var scene = UIFactory.OpenScene(ScenePath); // 기존 씬의 카메라와 조명을 유지
            UIFactory.RemoveRoots(scene, RootName); // 이전에 조립한 싱글 UI 교체
            UIFactory.CreateEventSystem(); // 실제 버튼 조작 입력 연결
            var root = ui.Canvas(RootName); // 기존 공통 해상도 적용
            BuildBackground(ui, root.transform); // 우주선과 창밖 성운이 보이는 허브 배경
            var planetMap = BuildPlanetMapBackground(root.transform); // 행성 선택에만 펼쳐지는 우주 배경
            var options = BuildSettingsButton(ui, root.transform); // 오른쪽 위 독립 설정 버튼
            var navigation = BuildNavigation(ui, root.transform, out var titleReturn); // 왼쪽의 화면 이동과 타이틀 복귀

            var home = OpenHubPanel(root.transform, "HubHomePanel"); // 우주선 그림을 가리지 않는 홈 본문
            var homeTitle = ui.Text("HomeTitle", home, "메인 허브", 55f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 허브의 첫 화면 제목
            UIFactory.Place(homeTitle.rectTransform, new Vector2(665f, 78f), new Vector2(-410f, 352f)); // 우주선 유리창 위에 표시하는 홈 제목
            var planetProgress = ui.Text("HubPlanetProgress", home, "", 24f, ui.Theme.textSecondary, FontStyles.Normal, TextAlignmentOptions.MidlineLeft); // 행성 도전에서 실제로 클리어한 수
            UIFactory.Place(planetProgress.rectTransform, new Vector2(590f, 46f), new Vector2(-447.5f, 297f)); // 허브 제목 아래 행성 진행도
            var actions = ui.Card("HubActions", home, new Vector2(527f, 474f), new Vector2(485f, 127f), PanelColor); // 홈 오른쪽의 도전 선택 영역
            var suspendedTitle = ui.Text("HubSuspendedTitle", actions, "중단된 도전", 26f, ui.Theme.accent, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 이어하기의 현재 보관 세션
            UIFactory.Place(suspendedTitle.rectTransform, new Vector2(455f, 42f), new Vector2(0f, 192f)); // 도전 카드 상단의 제목
            var suspendedArt = StageSelectPanelBuilder.BuildArtwork(actions, "HubSuspendedArtwork", new Vector2(455f, 128f), new Vector2(0f, 104f)); // 실제 중단 스테이지의 배경 미리보기
            var artworkShade = UIFactory.Image("HubSuspendedShade", actions, null, new Color32(6, 17, 27, 138)); // 그림 위 현재 방 번호의 대비 확보
            UIFactory.Place(artworkShade.rectTransform, new Vector2(455f, 128f), new Vector2(0f, 104f)); // 도전 미리보기와 같은 어두운 배경 범위
            var suspendedInfo = ui.Text("HubSuspendedInfo", actions, "", 25f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 알아볼 수 있는 스테이지 이름과 방 번호
            UIFactory.Place(suspendedInfo.rectTransform, new Vector2(415f, 87f), new Vector2(0f, 95f)); // 미리보기 안쪽 도전 위치
            var resume = ButtonAt(ui, actions, "HubContinue", "이어하기", new Vector2(0f, 3f), 455f, ButtonStyle.Primary); // 기존 스테이지 상태로 재입장
            ui.Divider(actions, 455f, 278f); // 중단된 도전과 새 도전의 구분선
            var select = ButtonAt(ui, actions, "HubStageSelect", "행성 탐색 →", new Vector2(0f, -82f), 455f, ButtonStyle.Secondary); // 새 도전에서 행성 선택으로 이동
            var entry = ButtonAt(ui, actions, "PrototypeStageStart", "프로토타입 바로 가기", new Vector2(0f, -154f), 455f, ButtonStyle.Secondary); // 저장된 기본 스테이지의 확인 경로
            var status = ui.Text("StageEntryStatus", actions, "", 22f, ui.Theme.textSecondary); // 실제 전환 상태 또는 실패 사유
            UIFactory.Place(status.rectTransform, new Vector2(455f, 40f), new Vector2(0f, -207f)); // 새 도전 아래의 입장 피드백
            var (partyPortraits, partyLabels, roster, changeFormation) = BuildHomeParty(ui, home); // 홈 아래 실제 편성의 초상화 카드

            var characters = HubPanel(ui, root.transform, "HubCharactersPanel", "캐릭터"); // 보유 캐릭터의 관리 화면 영역
            CharacterPanelBuilder.Build(ui, characters); // 게임 데이터로 보유 목록과 상세 화면 구성
            var growth = HubPanel(ui, root.transform, "HubGrowthPanel", "성장"); // 캐릭터 성장 화면 영역
            var overview = ui.Text("HubGrowthOverview", growth, "", 29f, ui.Theme.accent, FontStyles.Bold); // 성장에서 확인할 공용 재화
            UIFactory.Place(overview.rectTransform, new Vector2(455f, 48f), new Vector2(362f, 225f)); // 성장 목록 위의 현재 재화 표시
            var growthPanel = GrowthPanelBuilder.Build(ui, growth); // 마스터리 레벨과 대표 스킬 강화를 실제 저장에 연결
            var formation = HubPanel(ui, root.transform, "HubFormationPanel", "파티 편성"); // 메인과 패시브 편성 접근
            PartyFormationPanelBuilder.Build(ui, formation); // 편성 역할과 보유 캐릭터 후보 연결
            var stages = OpenHubPanel(root.transform, "HubStagesPanel"); // 행성과 스테이지의 공용 탐색 본문
            var stageSelection = StageSelectPanelBuilder.Build(ui, stages); // 카탈로그와 입장 확인 화면 조립
            var panels = new[] { home.gameObject, characters.gameObject, growth.gameObject, formation.gameObject, stages.gameObject }; // 허브 내비게이션 순서와 일치하는 화면들
            for (var i = 1; i < panels.Length; i++) panels[i].SetActive(false); // 홈 이외의 패널은 처음에 숨김

            var coach = FirstPlayCoachBuilder.Build(ui, (RectTransform)root.transform, hub: true); // 우주선의 리아와 행성 선택 시범 조립
            var settings = TitleUIBuilder.BuildSettingsPanel(ui, root.transform); // 기존 공통 볼륨 창 재사용
            var screen = root.AddComponent<MainHubScreen>(); // 버튼과 실제 스테이지 진입 동작 연결
            UIFactory.Wire(screen, ("firstPlayCoach", coach)); // 허브 상태에 따라 갱신할 실제 안내 연결
            UIFactory.Wire(screen, ("startPrototype", entry), ("returnTitle", titleReturn), ("settingsButton", options), ("settings", settings), ("status", status), // 기존 입장과 진입 조작
                ("resume", resume), ("selectStage", select), ("rosterProgress", roster), // 보유 캐릭터 정보와 스테이지 진입
                ("growthOverview", overview), ("stageSelection", stageSelection), ("planetProgress", planetProgress)); // 성장 화면 잔액과 행성 카탈로그 연결
            UIFactory.Wire(screen, ("suspendedInfo", suspendedInfo), ("suspendedArtwork", suspendedArt), ("changeFormation", changeFormation)); // 중단 도전 미리보기와 편성 이동 연결
            UIFactory.WireArray(screen, "partyPortraits", partyPortraits); // 메인과 패시브의 초상화 자리 연결
            UIFactory.WireArray(screen, "partyLabels", partyLabels); // 저장한 캐릭터별 이름과 레벨 자리 연결
            UIFactory.Wire(stageSelection, ("hub", screen), ("gatewayBackdrop", planetMap)); // 스테이지 입장과 행성 선택 배경 연결
            UIFactory.Wire(growthPanel, ("hub", screen)); // 성장 확정 뒤 허브 재화 표시 갱신
            UIFactory.WireArray(screen, "panels", panels); // 같은 씬의 각 내부 패널
            UIFactory.WireArray(screen, "navigation", navigation); // 왼쪽 내비게이션과 패널을 연결
            UIFactory.SetLayerRecursively(root, LayerMask.NameToLayer("UI")); // 버튼과 설정 전체 UI 레이어와 동일하게 적용
            UIFactory.SaveScene(scene); // 빌드에서 사용할 허브 씬 저장
            Debug.Log("[MainHubUIBuilder] 02_MainHub 화면 조립 완료"); // 배치 실행 완료 결과 출력
        } // 허브 씬 조립 끝

        private static void BuildBackground(UIFactory ui, Transform parent) // 스케일이 다른 화면에서도 우주선 배경 채우기
        { // 우주선 배경 조립 시작
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Generated/mainhub_spaceship_background.png"); // 사용자가 지정한 원본 우주선 배경
            if (sprite == null) // 원본 에셋 임포트 전의 기본 표시
            { // 배경 호환 시작
                ui.Background(parent); // 기존 허브 테마 배경 표시
                return; // 우주선 원본이 없는 씬 구성 완료
            } // 배경 호환 끝
            var background = UIFactory.Image("HubSpaceshipBackground", parent, sprite, Color.white); // 우주선 유리창과 가운데 수정 그림
            var fitter = background.gameObject.AddComponent<AspectRatioFitter>(); // 여러 화면에서도 원본 비율로 채우기
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // 화면 바깥만 자르는 배경 배치
            fitter.aspectRatio = sprite.rect.width / sprite.rect.height; // 실제 이미지의 가로 세로 비율
            var shade = UIFactory.Image("HubBackgroundShade", parent, null, new Color32(4, 13, 23, 43)); // 흰 제목과 배경의 가벼운 대비 확보
            UIFactory.Stretch(shade.rectTransform); // 화면 전체의 같은 밝기 보정
        } // 우주선 배경 조립 끝

        private static GameObject BuildPlanetMapBackground(Transform parent) // 행성 탐색 전용 성운 배경 배치
        { // 성운 배경 조립 시작
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Generated/mainhub_planet_map_background.png"); // 행성 선택용 우주 그림 원본
            if (sprite == null) return null; // 우주 원본 임포트 전의 기본 배경
            var background = UIFactory.Image("HubPlanetMapBackground", parent, sprite, Color.white); // 상단 조작과 지도 뒤에 그릴 배경
            var fitter = background.gameObject.AddComponent<AspectRatioFitter>(); // 창 크기에 맞추는 성운 원본
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // 화면 전체를 채우는 원본 비율
            fitter.aspectRatio = sprite.rect.width / sprite.rect.height; // 원본 이미지의 가로 세로 비율
            background.gameObject.SetActive(false); // 행성 지도 진입 전 성운 숨김
            return background.gameObject; // 행성 선택의 표시 전환 대상
        } // 성운 배경 조립 끝

        private static Button BuildSettingsButton(UIFactory ui, Transform parent) // 전투와 같은 톱니바퀴 설정 버튼 조립
        { // 독립 설정 버튼 조립 시작
            var button = ui.Button("HubSettingsButton", parent, "", ButtonStyle.Secondary); // 공통 설정 창을 여는 아이콘 버튼
            var rect = (RectTransform)button.transform; // 설정 버튼의 정사각형 위치
            UIFactory.Anchor(rect, Vector2.one, new Vector2(56f, 56f), new Vector2(-44f, -26f)); // 화면 오른쪽 위 여백과 클릭 범위
            UIFactory.ApplyDriveArtwork((Image)button.targetGraphic, "square-button"); // 전투와 같은 정사각형 프레임
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Generated/hud_gear.png"); // 전투에서 사용하는 톱니바퀴 그림
            var gear = UIFactory.Image("HubSettingsGear", rect, sprite, Color.white); // 톱니바퀴 원본 색 보존
            UIFactory.Place(gear.rectTransform, new Vector2(31f, 31f), Vector2.zero); // 정사각형 버튼 가운데의 아이콘
            return button; // 공통 설정 창의 입력 대상
        } // 독립 설정 버튼 조립 끝

        private static (Image[] portraits, TMP_Text[] labels, TMP_Text roster, Button edit) BuildHomeParty(UIFactory ui, RectTransform home) // 하단의 현재 파티와 편성 이동 버튼 조립
        { // 현재 파티 카드 조립 시작
            var panel = ui.Card("HubParty", home, new Vector2(1485f, 246f), new Vector2(0f, -280f), PanelColor); // 허브 아래에 놓는 현재 파티 전체 영역
            var title = ui.Text("HubPartyTitle", panel, "현재 파티", 31f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 확인 중인 파티 제목
            UIFactory.Place(title.rectTransform, new Vector2(350f, 50f), new Vector2(-527f, 83f)); // 파티 카드 위 왼쪽 제목
            var roster = ui.Text("HubRosterProgress", panel, "", 21f, ui.Theme.textSecondary, alignment: TextAlignmentOptions.MidlineRight); // 실제 보유 캐릭터 수 표시
            UIFactory.Place(roster.rectTransform, new Vector2(310f, 44f), new Vector2(370f, 83f)); // 편성 버튼과 간격을 둔 전체 보유 진행
            var edit = ButtonAt(ui, panel, "HubChangeFormation", "편성 변경", new Vector2(629f, 83f), 163f, ButtonStyle.Secondary); // 홈에서 현재 파티 편성 바로 변경
            ((RectTransform)edit.transform).sizeDelta = new Vector2(163f, 48f); // 파티 제목 행에 맞는 편성 버튼 높이
            var portraits = new Image[PartyFormation.SlotCount]; // 전투에 쓰는 대표 파티 네 자리의 초상화
            var labels = new TMP_Text[PartyFormation.SlotCount]; // 전투에 쓰는 파티원 이름과 레벨
            for (var index = 0; index < PartyFormation.SlotCount; index++) // 메인 한 명과 패시브 세 자리 순서
            { // 개별 파티 카드 조립 시작
                var card = ui.Card($"HubPartySlot{index + 1}", panel, new Vector2(350f, 143f), new Vector2(-546f + index * 364f, -27f), new Color32(16, 35, 51, 255)); // 역할과 초상화를 담는 자리
                portraits[index] = StageSelectPanelBuilder.BuildArtwork(card, $"HubPartyPortrait{index + 1}", new Vector2(130f, 127f), new Vector2(99f, 0f)); // 현재 슬롯의 캐릭터 초상 영역
                labels[index] = ui.Text($"HubPartyLabel{index + 1}", card, "", 22f, index == 0 ? ui.Theme.accent : ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 역할과 캐릭터 이름 및 레벨 글자
                UIFactory.Place(labels[index].rectTransform, new Vector2(192f, 101f), new Vector2(-64f, 0f)); // 오른쪽 초상과 겹치지 않는 카드 정보
            } // 개별 파티 카드 조립 끝
            return (portraits, labels, roster, edit); // 실제 저장 데이터와 연결할 홈 파티 참조
        } // 현재 파티 카드 조립 끝

        private static Button[] BuildNavigation(UIFactory ui, Transform parent, out Button titleReturn) // 모든 허브 내부 패널 메뉴 구성
        { // 허브 메뉴 배치 시작
            var frame = ui.Card("HubNavigation", parent, new Vector2(235f, 870f), new Vector2(-811f, -35f), PanelColor); // 우주선 내부 화면의 왼쪽 메뉴
            var names = new[] { "홈", "캐릭터", "성장", "파티 편성", "행성 탐색" }; // 각 메뉴 버튼의 표시 이름
            var buttons = new Button[names.Length]; // 내부 페이지마다 실제 버튼 준비
            for (var i = 0; i < buttons.Length; i++) // 세로 메뉴 순서로 버튼 조립
            { // 개별 내부 메뉴 버튼 시작
                var panel = (MainHubPanel)i; // 이 메뉴가 선택할 허브 내부 패널
                buttons[i] = ButtonAt(ui, frame, $"HubNav{panel}", names[i], new Vector2(0f, 341f - 82f * i), 203f, ButtonStyle.Secondary); // 고정 위치의 실제 메뉴
                var colors = buttons[i].colors; // 상호작용 상태에 따른 메뉴 색상
                colors.disabledColor = new Color32(255, 227, 181, 255); // 현재 열려 있는 메뉴의 따뜻한 표시
                buttons[i].colors = colors; // 현재 메뉴 색을 다른 메뉴와 구분
                var fade = new SerializedObject(buttons[i].GetComponent<ProjectP.UI.SelectableLabelFade>()); // 현재 메뉴 글자의 투명도 설정
                fade.FindProperty("disabledAlpha").floatValue = 1f; // 현재 선택한 메뉴 제목의 가독성 유지
                fade.ApplyModifiedPropertiesWithoutUndo(); // 메뉴 상태의 글자 표시 저장
            } // 개별 내부 메뉴 버튼 끝
            ui.Divider(frame, 186f, 774f); // 내부 메뉴와 타이틀 복귀를 구분하는 하단 줄
            titleReturn = ButtonAt(ui, frame, "HubReturnTitle", "← 타이틀", new Vector2(0f, -387f), 203f, ButtonStyle.Secondary); // 기본 메뉴로 돌아가기
            return buttons; // 홈 화면을 이동할 공통 메뉴
        } // 허브 메뉴 배치 끝

        private static RectTransform OpenHubPanel(Transform parent, string name) // 우주선 배경을 보여 주는 허브 본문
        { // 투명 허브 본문 배치 시작
            var panel = UIFactory.Rect(name, parent); // 겹치는 화면만 바꾸는 투명한 본문 영역
            UIFactory.Place(panel, new Vector2(1540f, 870f), new Vector2(145f, -35f)); // 왼쪽 메뉴와 상단 정보 옆의 화면 범위
            return panel; // 홈과 행성 선택을 배치할 투명한 부모
        } // 투명 허브 본문 배치 끝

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

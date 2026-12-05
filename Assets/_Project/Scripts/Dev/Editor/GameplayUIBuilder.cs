using ProjectP.Data; // 공통 보드 크기와 편성 슬롯 수
using ProjectP.Gameplay.Battle; // 실제 적 카드와 배치 한도
using ProjectP.Gameplay.Puzzle; // 상시 표시할 실제 퍼즐 보드
using ProjectP.Gameplay.Stage; // 상태별 공통 HUD 제어
using TMPro; // 공통 화면 문구와 대표 스킬 이름
using UnityEditor; // 씬 조립 버튼과 직렬화 연결
using UnityEngine; // 씬 UI 좌표와 오브젝트
using UnityEngine.UI; // 공통 HUD 버튼

namespace ProjectP.EditorTools // 정식 Gameplay 씬 조립 영역
{ // Gameplay 조립 시작
    internal static class GameplayUIBuilder // 이동·전투·보상을 공유하는 한 씬의 공통 화면
    { // 게임 화면 조립 시작
        private const string ScenePath = "Assets/_Project/Scenes/03_Gameplay.unity"; // 빌드에 등록된 정식 게임 씬
        private const string RootName = "[GameplayUI]"; // 재조립 시 교체할 화면 루트
        private const float PartyColumnX = -755f; // 첨부 시안의 좌하단 파티 영역
        private const float SkillsColumnX = 796f; // 첨부 시안의 오른쪽 스킬 영역

        [MenuItem("Project P/Rebuild/03_Gameplay UI")] // 독립적인 Gameplay 화면 재생성 명령
        public static void Rebuild() => Build(UIFactory.Load()); // 에디터 메뉴와 배치 모드에서 공통 실행

        public static void Build(UIFactory ui) // 기획서 7.1의 공통 배치 적용
        { // Gameplay 씬 열기 시작
            var scene = UIFactory.OpenScene(ScenePath); // 카메라와 기존 조명을 유지한 정식 씬 열기
            UIFactory.RemoveRoots(scene, RootName); // 이전에 조립한 UI와 중복 이벤트 시스템 제거
            UIFactory.CreateEventSystem(); // 마우스와 키보드 입력 시스템 설치
            var root = ui.Canvas(RootName); // 1920×1080 공통 게임 화면
            var background = ui.Background(root.transform); // 탐험 화면과 전투 그림 아래의 공통 배경
            var battleBackground = UIFactory.Image("BattleBackground", background.transform, null, new Color(1f, 1f, 1f, 0.68f)); // 전투 HUD를 읽기 쉬운 밝기의 배경
            battleBackground.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // 화면 크기에 맞춘 원본 비율 채우기
            battleBackground.gameObject.SetActive(false); // 스테이지 세션을 받기 전에는 공통 배경 표시
            var minimap = BuildMinimap(ui, root.transform); // 오른쪽 위의 방문 경로 미니맵

            var puzzle = new GameObject("GameplayPuzzle").AddComponent<PuzzleManager>(); // 같은 씬에 유지하는 퍼즐 상태
            puzzle.transform.SetParent(root.transform, false); // Gameplay 안에서 생성하고 씬 종료 시 함께 정리
            var settings = new SerializedObject(puzzle); // 입력을 전투 단계에서 열도록 보드 설정
            settings.FindProperty("autoNextTurn").boolValue = false; // 자동 턴 소모 비활성
            settings.FindProperty("externalTurnFlow").boolValue = true; // 외부 전투 관리자의 시작 제어
            settings.ApplyModifiedPropertiesWithoutUndo(); // 정식 Gameplay 씬에 보드 설정 저장

            var header = UIFactory.Rect("GameplayHeader", root.transform); // 배경 패널 없는 상단 정보 그룹
            UIFactory.Place(header, new Vector2(1840f, 66f), new Vector2(0f, 495f)); // 상단 가장자리 가까이 정보 배치
            var objective = ui.Text("GameplayObjective", header, "스테이지 선택", 31f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 좌상단 현재 스테이지·방 정보
            objective.enableAutoSizing = true; // 방 유형과 턴 번호가 늘어날 때 글자 크기 조절
            objective.fontSizeMin = 19f; // 진행 정보의 가독성 하한
            objective.fontSizeMax = 31f; // 기존 좌상단 문구 크기 유지
            UIFactory.Place(objective.rectTransform, new Vector2(580f, 55f), new Vector2(-610f, 0f)); // 왼쪽 위의 진행 정보
            PuzzleTestBuilder.BuildFeverGauge(ui, header, puzzle); // 상단 중앙에 실제 피버 표시
            var options = AddButton(ui, header, "GameplaySettings", "", new Vector2(886f, 0f), 56f); // 오른쪽 위 정사각형 설정 버튼
            var optionsRect = (RectTransform)options.transform; // 버튼의 정사각형 크기 적용
            optionsRect.sizeDelta = new Vector2(56f, 56f); // 아이콘과 클릭 범위의 같은 가로·세로 크기
            var gear = UIFactory.Image("SettingsGear", optionsRect, LoadHudIcon("gear"), ui.Theme.textPrimary); // 설정용 톱니바퀴 심벌
            UIFactory.Place(gear.rectTransform, new Vector2(31f, 31f), Vector2.zero); // 버튼 중앙의 아이콘
            var runCurrency = ui.Text("GameplayRunCurrency", header, "", 24f, ui.Theme.accent, FontStyles.Bold); // 스테이지 임시 재화 표시
            UIFactory.Place(runCurrency.rectTransform, new Vector2(274f, 50f), new Vector2(659f, 0f)); // 설정 버튼 왼쪽의 재화 표시

            var config = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset").Puzzle; // 실제 보드 행과 열 정의
            var board = PuzzleTestBuilder.BuildBoard(ui, root.transform, puzzle, PuzzleTestBuilder.BoardSize(config), new Vector2(30f, -252f), 0.90f); // 분홍색 상자에 맞춘 보드와 실제 입력 영역
            var boardCard = (RectTransform)board.transform.parent; // 실제 보석판을 담는 외곽 카드
            var boardLockHint = BuildBoardLock(ui, boardCard); // 입력이 잠겼을 때 보드 위에 뜨는 상황 안내
            PuzzleTestBuilder.BuildActionPointTab(ui, boardCard, puzzle, boardCard.rect.yMax, scale: 0.72f); // 퍼즐판 위쪽 테두리 가운데 행동력 배치
            var (health, mainPortrait, mainHealthFill) = BuildMainStatus(ui, root.transform); // 메인 초상화, 체력 및 보호막 배치
            var (skills, skillPortraits, skillIcons) = BuildSkillSlots(ui, root.transform); // 오른쪽의 초상화와 아이콘이 있는 네 대표 스킬
            var tutorial = BuildTutorial(ui, root.transform); // 보드 밖에서 여는 조작 안내와 고정 피드백 위치

            var (exploration, _) = StatePanel(ui, root.transform, "GameplayExploration", "이동", ""); // 목적지 정보를 숨기는 탐험 상황 영역
            var rooms = BuildRoomButtons(ui, exploration); // 격자 방향과 일치하는 화살표 버튼
            var battle = UIFactory.Rect("GameplayBattle", root.transform); // 확대된 적을 배치하는 전투 영역
            UIFactory.Stretch(battle); // 현재 패널에 독립된 중앙 전투 영역
            var enemyCards = BuildEnemyStrip(ui, battle); // 실제 적 정보와 대상 선택 카드
            var battlePass = AddButton(ui, battle, "GameplayBattlePass", "턴 넘기기", new Vector2(SkillsColumnX, 7f), 226f); // 오른쪽 스킬 패널 위의 턴 넘기기
            var battleError = ui.Text("GameplayBattleError", battle, "", 23f, ui.Theme.danger); // 전투 데이터 준비 실패 메시지
            UIFactory.Place(battleError.rectTransform, new Vector2(980f, 48f), Vector2.zero); // 전투 상황 영역 가운데 오류 안내
            var (reward, rewardInfo) = StatePanel(ui, root.transform, "GameplayReward", "전투 승리", "보상을 확인합니다."); // 보상 확인 패널과 지급 안내
            var (defeat, _) = StatePanel(ui, root.transform, "GameplayDefeat", "전투 패배", "현재 방의 전투에 다시 도전합니다."); // 같은 방 재도전 패널
            var (cleared, clearInfo) = StatePanel(ui, root.transform, "GameplayCleared", "스테이지 클리어", "허브로 돌아갑니다."); // 클리어 후 복귀 패널과 정산 안내
            var (missing, _) = StatePanel(ui, root.transform, "GameplayMissingSession", "스테이지 선택", "허브에서 스테이지를 선택하세요."); // 진입 데이터가 없을 때 안내
            rewardInfo.gameObject.name = "GameplayRewardInfo"; // 실제 테스트와 UI가 읽는 지급 글자
            clearInfo.enableAutoSizing = true; // 최초 보상 문구까지 표시할 수 있게 크기 조절
            clearInfo.fontSizeMin = 18f; // 긴 정산 문구의 가독성 하한
            clearInfo.fontSizeMax = 25f; // 공통 결과 설명 크기 상한
            var rewardContinue = AddButton(ui, reward, "GameplayRewardContinue", "계속", new Vector2(0f, -73f)); // 확인 후 이동 복귀
            var retry = AddButton(ui, defeat, "GameplayRetry", "재도전", new Vector2(0f, -73f)); // 전투 재도전
            var clearedReturn = AddButton(ui, cleared, "GameplayClearedReturn", "허브로", new Vector2(0f, -73f)); // 클리어 후 허브 복귀
            var missingReturn = AddButton(ui, missing, "GameplayMissingReturn", "허브로", new Vector2(0f, -73f)); // 스테이지 선택을 위한 허브 진입
            var shop = ui.Card("GameplayShop", root.transform, new Vector2(1410f, 340f), new Vector2(0f, 218f)); // 보드 위의 상점 패널
            var shopTitle = ui.Text("ShopTitle", shop, "상점", 38f, ui.Theme.textPrimary, FontStyles.Bold); // 상태 패널 제목
            UIFactory.Place(shopTitle.rectTransform, new Vector2(340f, 60f), new Vector2(0f, 125f)); // 상단 가운데 상점 제목
            var shopOffers = new Button[RoomShopProgress.SlotCount]; // 독립 구매 슬롯 네 개
            for (var index = 0; index < shopOffers.Length; index++) // 같은 너비로 상품 버튼 배치
            { // 상품 카드 배치 시작
                var item = AddButton(ui, shop, $"GameplayShopOffer{index + 1}", "", new Vector2(-480f + index * 320f, 24f), 298f); // 이름과 효과와 가격을 표시할 카드
                ((RectTransform)item.transform).sizeDelta = new Vector2(298f, 120f); // 상품 설명 세 줄의 클릭 범위
                item.GetComponentInChildren<TMP_Text>().fontSize = 21f; // 긴 아이템 설명의 가독성
                shopOffers[index] = item; // 실제 판매 상태를 연결할 슬롯
            } // 상품 카드 배치 끝
            var shopStatus = ui.Text("GameplayShopStatus", shop, "", 22f, ui.Theme.textSecondary); // 갱신 및 거래 상태 설명
            UIFactory.Place(shopStatus.rectTransform, new Vector2(670f, 44f), new Vector2(0f, -68f)); // 상품 아래의 안내 글자
            var shopRefresh = AddButton(ui, shop, "GameplayShopRefresh", "갱신 · 50", new Vector2(-157f, -123f), 270f); // 진열 갱신 비용과 버튼
            var shopLeave = AddButton(ui, shop, "GameplayShopLeave", "나가기", new Vector2(157f, -123f), 270f); // 탐험 복귀 버튼
            var (eventPanel, eventDescription) = StatePanel(ui, root.transform, "GameplayEvent", "", ""); // 보드 위의 사건 설명과 선택 영역
            var eventTitle = eventPanel.Find("Title").GetComponent<TMP_Text>(); // 방별 제목을 연결할 글자
            var eventOptions = new Button[EventData.MaxChoices]; // 사건 데이터와 일치하는 최대 선택 수
            for (var index = 0; index < eventOptions.Length; index++) // 이동 패널과 같은 가로 위치에 고정
            { // 사건 선택 버튼 조립 시작
                var option = AddButton(ui, eventPanel, $"GameplayEventChoice{index + 1}", "", new Vector2(-344f + index * 344f, -74f), 330f); // 행동과 결과가 보이는 선택
                ((RectTransform)option.transform).sizeDelta = new Vector2(330f, 70f); // 선택 설명 두 줄을 담는 범위
                option.GetComponentInChildren<TMP_Text>().fontSize = 20f; // 일반 버튼보다 긴 결과의 글자 크기
                eventOptions[index] = option; // 실제 선택지 설정을 연결할 버튼
            } // 사건 선택 버튼 조립 끝
            var (recovery, recoveryText) = StatePanel(ui, root.transform, "GameplayRecovery", "회복", ""); // 보드 위 체력 회복 안내
            var recoveryConfirm = AddButton(ui, recovery, "GameplayRecoveryConfirm", "확인", new Vector2(0f, -73f)); // 현재 방의 회복 확정
            var story = ui.Card("GameplayStory", root.transform, new Vector2(1100f, 355f), new Vector2(0f, 220f)); // 중앙 삽화와 아래 대화의 스토리 패널
            var storyTitle = ui.Text("GameplayStoryTitle", story, "", 34f, ui.Theme.textPrimary, FontStyles.Bold); // 장면 제목과 페이지 위치
            UIFactory.Place(storyTitle.rectTransform, new Vector2(940f, 46f), new Vector2(0f, 144f)); // 스토리 상단 장면 이름
            var storyIllustration = UIFactory.Image("GameplayStoryIllustration", story, null, Color.white); // 원본의 장면별 이미지 표시
            storyIllustration.preserveAspect = true; // 장면 삽화 종횡비 유지
            UIFactory.Place(storyIllustration.rectTransform, new Vector2(404f, 135f), new Vector2(0f, 37f)); // 대화 위의 중앙 삽화
            var storyText = ui.Text("GameplayStoryText", story, "", 24f, ui.Theme.textSecondary); // 현재 장면의 대사
            UIFactory.Place(storyText.rectTransform, new Vector2(970f, 67f), new Vector2(0f, -74f)); // 중앙 삽화 아래의 대화 영역
            var storyNext = AddButton(ui, story, "GameplayStoryNext", "다음", new Vector2(0f, -139f)); // 대화 진행 버튼
            var statePanels = new[] { exploration.gameObject, battle.gameObject, reward.gameObject, defeat.gameObject, cleared.gameObject, shop.gameObject, eventPanel.gameObject, recovery.gameObject, story.gameObject }; // 공통 HUD의 상태 패널 표시 순서
            foreach (var panel in statePanels) panel.SetActive(false); // 세션 처리 전 겹쳐 보이는 패널 방지

            UIFactory.Wire(board, ("cancelOverlay", PuzzleTestBuilder.BuildCancelOverlay(ui, root.transform))); // 공통 보드 외부 취소 표시
            var optionsPanel = TitleUIBuilder.BuildSettingsPanel(ui, root.transform); // 기존 설정 창을 조립해 재사용
            var controller = root.AddComponent<GameplayUIController>(); // 세션 수신과 패널 전환 연결
            UIFactory.Wire(controller, ("battleBackground", battleBackground)); // 스테이지 정의를 전투 배경에 표시
            UIFactory.Wire(controller, ("boardLockHint", boardLockHint), ("minimap", minimap)); // 보드 잠금 문구와 미니맵 연결
            UIFactory.Wire(controller, ("objective", objective), ("health", health), ("noSessionPanel", missing.gameObject), // 공통 진행 정보와 초기 안내 연결
                ("puzzle", puzzle), ("battlePass", battlePass), ("battleError", battleError), // 실제 전투 입력과 데이터 상태 연결
                ("runCurrency", runCurrency), ("rewardInfo", rewardInfo), ("clearInfo", clearInfo), // 재화와 실제 전투·클리어 지급 내역 연결
                ("continueReward", rewardContinue), ("retry", retry), ("clearedReturn", clearedReturn), ("missingReturn", missingReturn), // 상태 패널 조작 연결
                ("settingsButton", options), ("settings", optionsPanel)); // 기존 설정 패널 연결
            UIFactory.Wire(controller, ("tutorial", tutorial)); // 실제 입력 결과를 안내에 전달
            UIFactory.Wire(controller, ("mainPortrait", mainPortrait), ("mainHealthFill", mainHealthFill), // 왼쪽 캐릭터 초상화와 체력 막대
                ("swordIcon", LoadHudIcon("sword")), ("arcaneIcon", LoadHudIcon("arcane")), // 물리와 마법 스킬의 아이콘
                ("shieldIcon", LoadHudIcon("shield")), ("crystalsIcon", LoadHudIcon("crystals"))); // 보호막과 보드 조작 아이콘
            UIFactory.Wire(controller, ("shopRefresh", shopRefresh), ("shopLeave", shopLeave), ("shopStatus", shopStatus)); // 상점 조작과 안내 연결
            UIFactory.WireArray(controller, "shopOffers", shopOffers); // 네 정식 슬롯 직렬화
            UIFactory.Wire(controller, ("eventTitle", eventTitle), ("eventDescription", eventDescription)); // 사건별 표시 문구 연결
            UIFactory.WireArray(controller, "eventOptions", eventOptions); // 사건 선택 순서와 버튼 연결
            UIFactory.Wire(controller, ("recoveryText", recoveryText), ("recoveryConfirm", recoveryConfirm), ("storyTitle", storyTitle), ("storyText", storyText), ("storyIllustration", storyIllustration), ("storyNext", storyNext)); // 회복 확정과 스토리 진행 연결
            UIFactory.WireArray(controller, "skills", skills); // 실제 공통 스킬 사용 연결
            UIFactory.WireArray(controller, "skillPortraits", skillPortraits); // 네 슬롯의 실제 캐릭터 초상화
            UIFactory.WireArray(controller, "skillIcons", skillIcons); // 네 슬롯의 스킬 아이콘 위치
            UIFactory.WireArray(controller, "enemies", enemyCards); // 적 행동과 대상 선택 표시 연결
            UIFactory.WireArray(controller, "roomButtons", rooms); // 이동 방향 버튼을 현재 방 연결과 연동
            UIFactory.WireArray(controller, "statePanels", statePanels); // Scene을 유지한 상태 패널 전환
            UIFactory.SetLayerRecursively(root, LayerMask.NameToLayer("UI")); // 공통 캔버스에 UI 레이어 적용
            UIFactory.SaveScene(scene); // 빌드가 읽을 실제 Scene 에셋 저장
            Debug.Log("[GameplayUIBuilder] 03_Gameplay 화면 조립 완료"); // 배치 검증용 결과 표시
        } // Gameplay 씬 저장 끝

        internal static TMP_Text BuildBoardLock(UIFactory ui, RectTransform boardCard) // 잠긴 보드를 완전히 덮는 회색 안내
        { // 보드 잠금 화면 조립 시작
            var overlay = UIFactory.Image("BoardLock", boardCard, null, new Color32(72, 74, 79, 255), raycast: true); // 회색 면과 보드 입력 차단
            UIFactory.Stretch(overlay.rectTransform); // 퍼즐 보석과 그림자 영역을 모두 덮는 크기
            var hint = ui.Text("Hint", overlay.transform, "화살표를 눌러 이동할 방을 선택하세요.", 39f, Color.white, FontStyles.Bold); // 다음 행동 문구
            UIFactory.Stretch(hint.rectTransform, -40f); // 여러 화면비에서도 글자 주변 여유 유지
            return hint; // 실제 화면 상태에서 바꿀 문구 연결
        } // 보드 잠금 화면 조립 끝

        internal static GameplayMinimapView BuildMinimap(UIFactory ui, Transform parent) // 화면 오른쪽 위의 정사각 미니맵
        { // 방문 지도 조립 시작
            var panel = ui.Card("GameplayMinimap", parent, new Vector2(132f, 132f), Vector2.zero); // 방문 경로를 담는 어두운 네모 카드
            panel.anchorMin = Vector2.one; // 오른쪽 위 기준점 고정
            panel.anchorMax = Vector2.one; // 화면 폭이 달라도 오른쪽 위 유지
            panel.pivot = Vector2.one; // 정사각 패널 오른쪽 위를 좌표 기준으로 사용
            panel.anchoredPosition = new Vector2(-31f, -90f); // 설정 버튼 아래의 화면 여백
            panel.Find("Body").GetComponent<Image>().raycastTarget = false; // 미니맵 뒤 조작을 막지 않도록 설정
            var graphic = UIFactory.Rect("VisitedRooms", panel).gameObject.AddComponent<GameplayMinimapView>(); // 방문 경로와 현재 방을 직접 렌더링
            graphic.raycastTarget = false; // 지도 표식은 클릭 입력을 받지 않음
            UIFactory.Stretch(graphic.rectTransform); // 정사각형 안쪽에 방문한 방 그리기
            panel.gameObject.SetActive(false); // 스테이지 입장까지 미니맵 숨김
            return graphic; // 현재 세션을 전달받을 그리기 컴포넌트
        } // 방문 지도 조립 끝

        internal static Button[] BuildRoomButtons(UIFactory ui, RectTransform exploration) // 방향 고정 화살표 버튼 조립
        { // 방향 버튼 조립 시작
            var routeArrow = LoadHudIcon("move_arrow"); // 직접 제작한 위쪽 화살표 원본
            var positions = new[] { new Vector2(-246f, -40f), new Vector2(0f, -40f), new Vector2(246f, -40f), new Vector2(0f, -94f) }; // 좌·상·우 고정 자리와 가운데 아래 자리
            var rotations = new[] { 90f, 0f, -90f, 180f }; // 같은 심벌을 실제 방향으로 회전
            var buttons = new Button[positions.Length]; // 이동 화면에서 연결된 방향만 표시할 버튼 묶음
            for (var i = 0; i < buttons.Length; i++) // 네 방향의 그림 버튼 추가
            { // 한 방향 버튼 조립 시작
                var button = AddButton(ui, exploration, $"GameplayMove{i + 1}", "", positions[i], 128f); // 방 이름을 표시하지 않는 버튼
                var rect = (RectTransform)button.transform; // 화살표 이미지 주변의 클릭 영역
                rect.sizeDelta = new Vector2(128f, 46f); // 가운데 두 버튼을 세로로 나란히 놓을 높이
                var icon = UIFactory.Image("MoveArrow", rect, routeArrow, ui.Theme.accent); // 방향을 한눈에 보여주는 화살표
                UIFactory.Place(icon.rectTransform, new Vector2(40f, 40f), Vector2.zero); // 클릭 영역 가운데 화살표 배치
                icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotations[i]); // 왼쪽·위·오른쪽 또는 아래를 가리키는 회전
                buttons[i] = button; // 고정 방향 인덱스와 버튼 연결
            } // 한 방향 버튼 조립 끝
            return buttons; // 실제 탐험에서 연결할 네 방향 버튼
        } // 방향 버튼 조립 끝

        private static GameplayTutorial BuildTutorial(UIFactory ui, Transform parent) // 게임 화면에 조작 도움말과 피드백 배치
        { // 조작 도움말 조립 시작
            var view = parent.gameObject.AddComponent<GameplayTutorial>(); // 같은 캔버스에 연결할 조작 안내 제어
            var panel = ui.Card("GameplayTutorialPanel", parent, new Vector2(350f, 150f), new Vector2(PartyColumnX, -63f)); // 왼쪽 파티 영역 위의 조작 도움말
            var lesson = ui.Text("GameplayTutorialLesson", panel, "", 22f, ui.Theme.textPrimary); // 현재 해야 할 조작 안내
            UIFactory.Place(lesson.rectTransform, new Vector2(305f, 74f), new Vector2(0f, 24f)); // 두세 줄 안내 영역
            var close = AddButton(ui, panel, "GameplayTutorialClose", "닫기", new Vector2(0f, -46f), 145f); // 조작을 계속할 안내 접기
            ((RectTransform)close.transform).sizeDelta = new Vector2(145f, 42f); // 안내 본문을 가리지 않는 버튼 높이
            var open = AddButton(ui, parent, "GameplayTutorialOpen", "조작 안내", new Vector2(PartyColumnX, -470f), 180f); // 왼쪽 파티 영역 아래의 조작 안내
            var feedback = ui.Text("GameplayPuzzleFeedback", parent, "", 19f, ui.Theme.accent, FontStyles.Bold); // 퍼즐 조작과 처리 결과 문구
            UIFactory.Place(feedback.rectTransform, new Vector2(274f, 28f), new Vector2(SkillsColumnX, -39f)); // 행동력 칩과 겹치지 않는 오른쪽 피드백 위치
            feedback.raycastTarget = false; // 일시적인 글자 위로 지나는 조작 허용
            panel.gameObject.SetActive(false); // 도전 준비 이전 안내 패널 숨김
            UIFactory.Wire(view, ("panel", panel.gameObject), ("open", open), ("close", close), ("lesson", lesson), ("feedback", feedback)); // 읽을 진행과 버튼 참조 지정
            return view; // Gameplay 초기화에 연결할 안내 제어
        } // 조작 도움말 조립 끝

        private static (TMP_Text health, Image portrait, RectTransform fill) BuildMainStatus(UIFactory ui, Transform parent) // 메인 캐릭터 초상화와 상태 배치
        { // 메인 캐릭터 HUD 시작
            var panel = ui.Card("GameplayMain", parent, new Vector2(354f, 212f), new Vector2(PartyColumnX, -319f)); // 첨부 시안의 왼쪽 파란색 영역
            var portrait = UIFactory.Image("MainPortrait", panel, null, Color.white); // 캐릭터 ID 대신 노출할 초상화
            portrait.preserveAspect = true; // 파티 초상화의 비율 유지
            UIFactory.Place(portrait.rectTransform, new Vector2(150f, 150f), new Vector2(-89f, 0f)); // 체력 정보 왼쪽의 초상화
            var health = ui.Text("GameplayHealth", panel, "메인 캐릭터", 20f, ui.Theme.textPrimary, FontStyles.Bold); // 가로 한 줄의 체력 수치와 선택적 보호막 표시
            UIFactory.Place(health.rectTransform, new Vector2(176f, 64f), new Vector2(83f, 24f)); // 네 자리 체력도 초상화 옆에 맞춘 크기
            var (bar, fill) = ui.Bar("MainHealthBar", panel, new Vector2(155f, 13f), ui.Theme.danger); // 메인 캐릭터 체력 막대
            UIFactory.Place(bar, bar.sizeDelta, new Vector2(83f, -29f)); // 현재 체력 숫자 아래의 체력 막대
            return (health, portrait, fill); // 실제 파티 상태를 표시할 화면 부품
        } // 메인 캐릭터 HUD 끝

        private static (Button[] buttons, Image[] portraits, Image[] icons) BuildSkillSlots(UIFactory ui, Transform parent) // 네 대표 스킬의 초상과 아이콘 조립
        { // 스킬 HUD 조립 시작
            var skills = ui.Card("GameplaySkills", parent, new Vector2(292f, 466f), new Vector2(SkillsColumnX, -293f)); // 첨부 시안의 갈색 상자에 맞춘 오른쪽 영역
            var buttons = new Button[1 + PartyFormation.PassiveSlotCount]; // 메인 스킬 1개와 패시브 스킬 3개
            var portraits = new Image[buttons.Length]; // 실제 편성 초상화 위치
            var icons = new Image[buttons.Length]; // 사용 중인 대표 스킬 아이콘 위치
            for (var i = 0; i < buttons.Length; i++) // 네 스킬 슬롯을 같은 위치에 유지
            { // 스킬 슬롯 배치 시작
                var button = AddButton(ui, skills, $"GameplaySkill{i + 1}", "", new Vector2(0f, 161f - 107f * i), 258f); // 초상화와 스킬 그림을 담는 버튼
                var rect = (RectTransform)button.transform; // 슬롯 내부 정렬의 기준
                rect.sizeDelta = new Vector2(258f, 96f); // 오른쪽 패널에 맞는 네 버튼 높이
                var text = button.GetComponentInChildren<TMP_Text>(); // 스킬명과 쿨타임 표시
                text.fontSize = 19f; // 긴 효과명도 읽히는 글자 크기
                UIFactory.Place(text.rectTransform, new Vector2(108f, 68f), new Vector2(66f, 0f)); // 스킬 그림 오른쪽의 안내
                var portrait = UIFactory.Image("Portrait", rect, null, Color.white); // 해당 캐릭터의 초상화
                portrait.preserveAspect = true; // 슬롯에서도 초상화가 늘어나지 않게 처리
                UIFactory.Place(portrait.rectTransform, new Vector2(74f, 74f), new Vector2(-84f, 0f)); // 슬롯 왼쪽의 캐릭터
                var icon = UIFactory.Image("SkillIcon", rect, null, Color.white); // 실제 대표 스킬을 구분하는 아이콘
                icon.preserveAspect = true; // 서로 다른 스킬 그림의 비율 유지
                UIFactory.Place(icon.rectTransform, new Vector2(37f, 37f), new Vector2(-19f, 0f)); // 초상화와 효과명 사이의 아이콘
                portraits[i] = portrait; // 편성에 따라 갱신할 그림 참조
                icons[i] = icon; // 대표 스킬에 따라 갱신할 그림 참조
                button.interactable = false; // 전투 진입 전과 이동 중엔 버튼 잠금
                buttons[i] = button; // 실제 대표 스킬을 실행할 공통 버튼 참조
            } // 스킬 슬롯 배치 끝
            return (buttons, portraits, icons); // 대표 스킬 조작과 이미지 참조
        } // 스킬 HUD 조립 끝

        private static EnemyHudView[] BuildEnemyStrip(UIFactory ui, RectTransform panel) // 큰 적 이미지의 정식 전투 위치
        { // 적 배치 영역 시작
            var strip = UIFactory.Rect("GameplayEnemyStrip", panel); // 실제 적 카드를 담을 가로 영역
            UIFactory.Place(strip, new Vector2(1700f, 390f), new Vector2(0f, 246f)); // 상단 정보와 보드 사이의 전투 공간
            var cards = new EnemyHudView[BattleEncounter.MaxEnemyCount]; // 정식 전투의 적 최대 수
            for (var i = 0; i < cards.Length; i++) // 지원하는 모든 적 카드 자리 조립
            { // 개별 적 카드 연결 시작
                cards[i] = BuildGameplayEnemy(ui, strip, i); // 이름과 체력 막대·남은 턴만 표시
                cards[i].gameObject.SetActive(false); // 실제 적 배치 전 기본 카드는 숨김
            } // 개별 적 카드 연결 끝
            return cards; // 실제 방의 적 배치에 연결할 참조
        } // 적 배치 영역 끝

        private static EnemyHudView BuildGameplayEnemy(UIFactory ui, Transform parent, int slot) // 정식 전투 전용 초상화와 세 가지 적 정보
        { // 정식 전투 적 표시 시작
            var root = UIFactory.Rect($"EnemySlot{slot + 1}", parent); // 등장 수에 맞춰 폭을 바꾸는 적 자리
            UIFactory.Place(root, new Vector2(478f, 390f), Vector2.zero); // 게임 중 동적 가로 배치의 초기값
            var hitArea = root.gameObject.AddComponent<Image>(); // 초상과 상태 영역 전체를 대상 선택 범위로 사용
            hitArea.color = Color.clear; // 적 이미지 뒤의 투명 클릭 영역
            var button = root.gameObject.AddComponent<Button>(); // 실제로 누르는 공격 대상
            button.targetGraphic = hitArea; // 화면 전체를 클릭할 루트 영역
            button.transition = Selectable.Transition.None; // 선택은 상태창 테두리 색으로 구분
            var portrait = UIFactory.Image("Portrait", root, null, Color.white); // 기존 적 스프라이트를 크게 표시
            portrait.preserveAspect = true; // 확대해도 적 이미지 비율 유지
            UIFactory.Place(portrait.rectTransform, new Vector2(464f, 302f), new Vector2(0f, 60f)); // 최대 크기의 적 스프라이트
            var stats = ui.Card("Stats", root, new Vector2(236f, 96f), new Vector2(0f, -141f)); // 이름·HP·행동 턴을 모은 작은 상태 배경
            stats.Find("Body").GetComponent<Image>().raycastTarget = false; // 투명 적 클릭 영역으로 입력 전달
            var name = ui.Text("NameLabel", root, "", 23f, ui.Theme.textPrimary, FontStyles.Bold); // 적 이름만 표시
            UIFactory.Place(name.rectTransform, new Vector2(220f, 28f), new Vector2(0f, -111f)); // 체력 위의 적 이름
            var (healthBar, fill) = ui.Bar("HpBar", root, new Vector2(198f, 21f), ui.Theme.danger); // 현재 상태를 보여주는 HP 막대
            UIFactory.Place(healthBar, healthBar.sizeDelta, new Vector2(0f, -143f)); // 이름 아래 HP 막대 위치
            var hp = ui.Text("HpLabel", root, "", 15f, ui.Theme.textPrimary, FontStyles.Bold); // 체력 바 안쪽의 실제 수치
            UIFactory.Place(hp.rectTransform, new Vector2(192f, 19f), new Vector2(0f, -143f)); // 막대에 수치를 포개 표시
            var count = ui.Text("CountLabel", root, "", 18f, ui.Theme.textSecondary, FontStyles.Bold); // 행동까지 남은 턴 수
            UIFactory.Place(count.rectTransform, new Vector2(220f, 26f), new Vector2(0f, -171f)); // HP 아래 남은 턴
            var view = root.gameObject.AddComponent<EnemyHudView>(); // 실제 적 체력과 행동 카운트 읽기
            UIFactory.Wire(view, ("portrait", portrait), ("nameLabel", name), ("hpLabel", hp), ("hpFill", fill), // 적 이미지·이름·체력 연결
                ("countLabel", count), ("border", stats.Find("Border").GetComponent<Image>())); // 남은 턴과 선택 테두리 연결
            return view; // 실제 전투의 적 위치에 연결할 참조
        } // 정식 전투 적 표시 끝

        private static Sprite LoadHudIcon(string icon) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Art/UI/Generated/hud_{icon}.png"); // HUD 전용 심벌 에셋 조회

        private static (RectTransform Panel, TMP_Text Body) StatePanel(UIFactory ui, Transform parent, string name, string title, string body) // 같은 상황 영역을 쓰는 상태 화면과 안내 참조
        { // 공통 상태 패널 조립 시작
            var panel = ui.Card(name, parent, new Vector2(1100f, 234f), new Vector2(0f, 188f)); // 공통 보드 위쪽의 상황 패널
            var heading = ui.Text("Title", panel, title, 42f, ui.Theme.textPrimary, FontStyles.Bold); // 상태와 결과 이름
            UIFactory.Place(heading.rectTransform, new Vector2(980f, 65f), new Vector2(0f, 55f)); // 중앙 패널 위쪽 제목
            var text = ui.Text("StateText", panel, body, 25f, ui.Theme.textSecondary); // 상태에 따른 설명 또는 다음 행동 내용
            UIFactory.Place(text.rectTransform, new Vector2(950f, 44f), new Vector2(0f, -6f)); // 제목 아래의 상태 정보
            return (panel, text); // 생성한 패널과 실제 안내 텍스트 참조
        } // 공통 상태 패널 조립 끝

        private static Button AddButton(UIFactory ui, Transform parent, string name, string label, Vector2 position, float width = 226f) // 기존 스타일의 Gameplay 버튼
        { // 상태 조작 버튼 조립 시작
            var button = ui.Button(name, parent, label, ButtonStyle.Secondary, 25f); // 다른 장면과 동일한 버튼 스타일
            UIFactory.Place(button.GetComponent<RectTransform>(), new Vector2(width, 52f), position); // 고정된 HUD 배치 좌표
            return button; // 실제 상태 전환과 연결할 참조
        } // 상태 조작 버튼 조립 끝
    } // 게임 화면 조립 끝
} // Gameplay 조립 끝

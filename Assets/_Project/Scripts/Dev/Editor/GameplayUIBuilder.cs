using ProjectP.Data; // 공통 보드 크기와 편성 슬롯 수
using ProjectP.Gameplay.Battle; // 실제 적 카드와 배치 한도
using ProjectP.Gameplay.Puzzle; // 상시 표시할 실제 퍼즐 보드
using ProjectP.Gameplay.Room; // 한 방의 최대 이동 방향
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

        [MenuItem("Project P/Rebuild/03_Gameplay UI")] // 독립적인 Gameplay 화면 재생성 명령
        public static void Rebuild() => Build(UIFactory.Load()); // 에디터 메뉴와 배치 모드에서 공통 실행

        public static void Build(UIFactory ui) // 기획서 7.1의 공통 배치 적용
        { // Gameplay 씬 열기 시작
            var scene = UIFactory.OpenScene(ScenePath); // 카메라와 기존 조명을 유지한 정식 씬 열기
            UIFactory.RemoveRoots(scene, RootName); // 이전에 조립한 UI와 중복 이벤트 시스템 제거
            UIFactory.CreateEventSystem(); // 마우스와 키보드 입력 시스템 설치
            var root = ui.Canvas(RootName); // 1920×1080 공통 게임 화면
            ui.Background(root.transform); // 기존 프로젝트 공통 배경

            var puzzle = new GameObject("GameplayPuzzle").AddComponent<PuzzleManager>(); // 같은 씬에 유지하는 퍼즐 상태
            puzzle.transform.SetParent(root.transform, false); // Gameplay 안에서 생성하고 씬 종료 시 함께 정리
            var settings = new SerializedObject(puzzle); // 입력을 전투 단계에서 열도록 보드 설정
            settings.FindProperty("autoNextTurn").boolValue = false; // 자동 턴 소모 비활성
            settings.FindProperty("externalTurnFlow").boolValue = true; // 외부 전투 관리자의 시작 제어
            settings.ApplyModifiedPropertiesWithoutUndo(); // 정식 Gameplay 씬에 보드 설정 저장

            var header = ui.Card("GameplayHeader", root.transform, new Vector2(1730f, 104f), new Vector2(0f, 449f)); // 공통 상단 영역
            var objective = ui.Text("GameplayObjective", header, "스테이지 선택", 31f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 좌상단 현재 스테이지·방 정보
            objective.enableAutoSizing = true; // 방 유형과 턴 번호가 늘어날 때 글자 크기 조절
            objective.fontSizeMin = 19f; // 진행 정보의 가독성 하한
            objective.fontSizeMax = 31f; // 기존 좌상단 문구 크기 유지
            UIFactory.Place(objective.rectTransform, new Vector2(510f, 58f), new Vector2(-554f, 0f)); // 고정 위치의 진행 정보
            PuzzleTestBuilder.BuildFeverGauge(ui, header, puzzle); // 상단 중앙에 실제 피버 표시
            var options = AddButton(ui, header, "GameplaySettings", "설정", new Vector2(739f, 0f), 151f); // 상단 오른쪽 공통 설정
            var runCurrency = ui.Text("GameplayRunCurrency", header, "", 24f, ui.Theme.accent, FontStyles.Bold); // 스테이지 임시 재화 표시
            UIFactory.Place(runCurrency.rectTransform, new Vector2(278f, 52f), new Vector2(487f, 0f)); // 공통 헤더의 고정 재화 위치

            var config = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset").Puzzle; // 실제 보드 행과 열 정의
            var board = PuzzleTestBuilder.BuildBoard(ui, root.transform, puzzle, PuzzleTestBuilder.BoardSize(config), new Vector2(0f, -251f), 0.75f); // 중앙 하단에 항상 유지할 실제 보드
            PuzzleTestBuilder.BuildActionPointTab(ui, root.transform, puzzle, -205f, -655f, 0.68f); // 보드를 가리지 않는 왼쪽 행동력 표시
            var profile = ui.Card("GameplayMain", root.transform, new Vector2(350f, 125f), new Vector2(-655f, -319f)); // 좌하단 메인 상태 영역
            var health = ui.Text("GameplayHealth", profile, "메인 캐릭터", 25f, ui.Theme.textPrimary, FontStyles.Bold); // 실제 체력 수치 글자
            UIFactory.Place(health.rectTransform, new Vector2(322f, 74f), Vector2.zero); // 공통 체력 표시 위치
            var skills = BuildSkillSlots(ui, root.transform); // 보드 오른쪽의 네 대표 스킬 조작
            var tutorial = BuildTutorial(ui, root.transform); // 보드 밖에서 여는 조작 안내와 고정 피드백 위치

            var (exploration, _) = StatePanel(ui, root.transform, "GameplayExploration", "이동", "연결된 방으로 이동합니다."); // 같은 씬의 이동 상황 영역
            var rooms = new Button[StageMapGenerator.MaxConnections]; // 실제로 연결할 수 있는 세 이동 방향
            for (var i = 0; i < rooms.Length; i++) // 탐험 패널의 연결 방향에 사용할 버튼 조립
            { // 연결 방 버튼 배치 시작
                rooms[i] = AddButton(ui, exploration, $"GameplayMove{i + 1}", "", new Vector2(-310f + i * 310f, -72f), 270f); // 방향과 방 유형을 표시할 고정 위치
            } // 연결 방 버튼 배치 끝
            var battle = ui.Card("GameplayBattle", root.transform, new Vector2(1310f, 314f), new Vector2(0f, 214f)); // 적 배치를 표시할 실제 전투 상황 영역
            var enemyCards = BuildEnemyStrip(ui, battle); // 실제 적 정보와 대상 선택 카드
            var battlePass = AddButton(ui, battle, "GameplayBattlePass", "턴 넘기기", new Vector2(541f, -112f), 180f); // 보석 없이 현재 턴 소비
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
            UIFactory.Wire(controller, ("objective", objective), ("health", health), ("noSessionPanel", missing.gameObject), // 공통 진행 정보와 초기 안내 연결
                ("puzzle", puzzle), ("battlePass", battlePass), ("battleError", battleError), // 실제 전투 입력과 데이터 상태 연결
                ("runCurrency", runCurrency), ("rewardInfo", rewardInfo), ("clearInfo", clearInfo), // 재화와 실제 전투·클리어 지급 내역 연결
                ("continueReward", rewardContinue), ("retry", retry), ("clearedReturn", clearedReturn), ("missingReturn", missingReturn), // 상태 패널 조작 연결
                ("settingsButton", options), ("settings", optionsPanel)); // 기존 설정 패널 연결
            UIFactory.Wire(controller, ("tutorial", tutorial)); // 실제 입력 결과를 안내에 전달
            UIFactory.Wire(controller, ("shopRefresh", shopRefresh), ("shopLeave", shopLeave), ("shopStatus", shopStatus)); // 상점 조작과 안내 연결
            UIFactory.WireArray(controller, "shopOffers", shopOffers); // 네 정식 슬롯 직렬화
            UIFactory.Wire(controller, ("eventTitle", eventTitle), ("eventDescription", eventDescription)); // 사건별 표시 문구 연결
            UIFactory.WireArray(controller, "eventOptions", eventOptions); // 사건 선택 순서와 버튼 연결
            UIFactory.Wire(controller, ("recoveryText", recoveryText), ("recoveryConfirm", recoveryConfirm), ("storyTitle", storyTitle), ("storyText", storyText), ("storyIllustration", storyIllustration), ("storyNext", storyNext)); // 회복 확정과 스토리 진행 연결
            UIFactory.WireArray(controller, "skills", skills); // 실제 공통 스킬 사용 연결
            UIFactory.WireArray(controller, "enemies", enemyCards); // 적 행동과 대상 선택 표시 연결
            UIFactory.WireArray(controller, "roomButtons", rooms); // 이동 방향 버튼을 현재 방 연결과 연동
            UIFactory.WireArray(controller, "statePanels", statePanels); // Scene을 유지한 상태 패널 전환
            UIFactory.SetLayerRecursively(root, LayerMask.NameToLayer("UI")); // 공통 캔버스에 UI 레이어 적용
            UIFactory.SaveScene(scene); // 빌드가 읽을 실제 Scene 에셋 저장
            Debug.Log("[GameplayUIBuilder] 03_Gameplay 화면 조립 완료"); // 배치 검증용 결과 표시
        } // Gameplay 씬 저장 끝

        private static GameplayTutorial BuildTutorial(UIFactory ui, Transform parent) // 게임 화면에 조작 도움말과 피드백 배치
        { // 조작 도움말 조립 시작
            var view = parent.gameObject.AddComponent<GameplayTutorial>(); // 같은 캔버스에 연결할 조작 안내 제어
            var panel = ui.Card("GameplayTutorialPanel", parent, new Vector2(350f, 150f), new Vector2(-655f, -88f)); // 보드 왼쪽에 겹침 없이 표시할 카드
            var lesson = ui.Text("GameplayTutorialLesson", panel, "", 22f, ui.Theme.textPrimary); // 현재 해야 할 조작 안내
            UIFactory.Place(lesson.rectTransform, new Vector2(305f, 74f), new Vector2(0f, 24f)); // 두세 줄 안내 영역
            var close = AddButton(ui, panel, "GameplayTutorialClose", "닫기", new Vector2(0f, -46f), 145f); // 조작을 계속할 안내 접기
            ((RectTransform)close.transform).sizeDelta = new Vector2(145f, 42f); // 안내 본문을 가리지 않는 버튼 높이
            var open = AddButton(ui, parent, "GameplayTutorialOpen", "조작 안내", new Vector2(-655f, -416f), 156f); // 첫 완료 이후에도 여는 안내
            var feedback = ui.Text("GameplayPuzzleFeedback", parent, "", 24f, ui.Theme.accent, FontStyles.Bold); // 보석 선택과 처리 단계의 문자 피드백
            UIFactory.Place(feedback.rectTransform, new Vector2(720f, 43f), new Vector2(0f, -487f)); // 보드 아래 비입력 영역
            feedback.raycastTarget = false; // 일시적인 글자 위로 지나는 조작 허용
            panel.gameObject.SetActive(false); // 도전 준비 이전 안내 패널 숨김
            UIFactory.Wire(view, ("panel", panel.gameObject), ("open", open), ("close", close), ("lesson", lesson), ("feedback", feedback)); // 읽을 진행과 버튼 참조 지정
            return view; // Gameplay 초기화에 연결할 안내 제어
        } // 조작 도움말 조립 끝

        private static Button[] BuildSkillSlots(UIFactory ui, Transform parent) // 네 대표 스킬의 공통 위치 조립
        { // 스킬 HUD 조립 시작
            var skills = ui.Card("GameplaySkills", parent, new Vector2(350f, 303f), new Vector2(655f, -252f)); // 보드 오른쪽의 고정 스킬 영역
            var buttons = new Button[1 + PartyFormation.PassiveSlotCount]; // 메인 스킬 1개와 패시브 스킬 3개
            for (var i = 0; i < buttons.Length; i++) // 네 스킬 슬롯을 같은 위치에 유지
            { // 스킬 슬롯 배치 시작
                var button = AddButton(ui, skills, $"GameplaySkill{i + 1}", "", new Vector2(0f, 99f - 66f * i), 298f); // 전투 연결에 사용할 스킬 버튼
                button.interactable = false; // 전투 진입 전과 이동 중엔 버튼 잠금
                buttons[i] = button; // 실제 대표 스킬을 실행할 공통 버튼 참조
            } // 스킬 슬롯 배치 끝
            return buttons; // 공통 화면에서 사용할 대표 스킬 조작
        } // 스킬 HUD 조립 끝

        private static EnemyHudView[] BuildEnemyStrip(UIFactory ui, RectTransform panel) // 개발 전투와 동일한 적 카드의 중앙 배치
        { // 적 배치 영역 시작
            var strip = UIFactory.Rect("GameplayEnemyStrip", panel); // 실제 적 카드를 담을 가로 영역
            UIFactory.Place(strip, new Vector2(1710f, 488f), new Vector2(0f, 9f)); // 보드 위의 전투 상황 위치
            strip.localScale = Vector3.one * 0.52f; // 최대 다섯 적과 턴 버튼이 화면에 맞도록 조절
            UIFactory.Row(strip, 24f); // 표시된 적 카드만 가운데 정렬
            var cards = new EnemyHudView[BattleEncounter.MaxEnemyCount]; // 정식 전투의 적 최대 수
            for (var i = 0; i < cards.Length; i++) // 지원하는 모든 적 카드 자리 조립
            { // 개별 적 카드 연결 시작
                cards[i] = BattleTestBuilder.BuildEnemyCard(ui, strip, i); // 동일한 체력·행동 예고·대상 선택 카드
                cards[i].gameObject.SetActive(false); // 실제 적 배치 전 기본 카드는 숨김
            } // 개별 적 카드 연결 끝
            return cards; // 실제 방의 적 배치에 연결할 참조
        } // 적 배치 영역 끝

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

using ProjectP.Data; // 실제 퍼즐 설정 조회
using ProjectP.Dev; // 개발 전투 결과 확인 컴포넌트
using ProjectP.Gameplay.Battle; // 재사용하는 적 HUD
using ProjectP.Gameplay.Puzzle; // 전투 모드에서 공유하는 실제 퍼즐 보드
using TMPro; // 화면 글자와 버튼 안내
using UnityEditor; // 조립 메뉴와 씬 에셋 편집
using UnityEngine; // 화면 색과 위치
using UnityEngine.UI; // 미리보기 입력 버튼

namespace ProjectP.EditorTools // 전투 개발 씬 조립 영역
{ // 에디터 도구 시작
    internal static class BattleTestBuilder // Dev_BattleTest 화면 조립
    { // 씬 조립 시작
        private const string ScenePath = "Assets/_Project/Scenes/Dev/Dev_BattleTest.unity"; // 실제 개발 씬 에셋
        private const string RootName = "[BattleTestUI]"; // 다시 만들 때 교체할 화면 묶음

        [MenuItem("Project P/Rebuild/Dev_BattleTest UI")] // 개발 씬 단독 조립 메뉴
        public static void Rebuild() => Build(UIFactory.Load()); // 메뉴와 배치 빌드에서 쓸 조립 진입점

        public static void Build(UIFactory ui) // 공통 UI 테마를 적용한 개발 씬 조립
        { // 화면 조립 시작
            var scene = UIFactory.OpenScene(ScenePath); // 개발 전투 씬 열기
            UIFactory.RemoveRoots(scene, RootName); // 이전에 생성한 UI만 교체
            UIFactory.CreateEventSystem(); // 공용 입력 이벤트 연결
            var root = ui.Canvas(RootName); // 1920×1080 기준 전투 개발 화면
            ui.Background(root.transform); // 기존 프로젝트의 공통 배경
            var banner = ui.Card("Header", root.transform, new Vector2(1660f, 104f), new Vector2(0f, 425f)); // 상단 제목과 배치 정보 영역
            var title = ui.Text("Title", banner, "적 행동 미리보기", 44f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 화면 목적 표시
            UIFactory.Place(title.rectTransform, new Vector2(780f, 62f), new Vector2(-390f, 0f)); // 상단 왼쪽 제목
            var count = ui.Text("WaveCount", banner, "적 배치  3 / 5", 29f, ui.Theme.accent, FontStyles.Bold, TextAlignmentOptions.MidlineRight); // 현재 배치와 최대치
            UIFactory.Place(count.rectTransform, new Vector2(380f, 56f), new Vector2(572f, 0f)); // 상단 오른쪽 배치 정보

            var strip = UIFactory.Rect("EnemyStrip", root.transform); // 적 카드의 가로 배치 영역
            UIFactory.Place(strip, new Vector2(1710f, 488f), new Vector2(0f, 180f)); // 보드 위쪽에 적 카드 배치
            strip.localScale = Vector3.one * 0.64f; // 보드와 다섯 적 카드를 한 화면에 맞춤
            UIFactory.Row(strip, 24f); // 활성 적 카드를 가운데로 정렬
            var cards = new EnemyHudView[BattleEncounter.MaxEnemyCount]; // 최대 동시 배치 수만큼 카드 준비
            for (var i = 0; i < cards.Length; i++) cards[i] = BuildEnemyCard(ui, strip, i); // 적 카드와 표시 부품 생성

            var config = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset").Puzzle; // 공통 퍼즐 보드의 크기와 설정
            var puzzle = new GameObject("BattlePuzzle").AddComponent<PuzzleManager>(); // 전투에서도 실제 퍼즐 런타임 사용
            puzzle.transform.SetParent(root.transform, false); // 전투 UI 재조립 대상에 포함
            var serialized = new SerializedObject(puzzle); // 전투 보드 설정 기록
            serialized.FindProperty("externalTurnFlow").boolValue = true; // 턴 관리자에서 보드 입력 시작
            serialized.FindProperty("autoNextTurn").boolValue = false; // 자동 턴 진행을 전투 화면에 위임
            serialized.ApplyModifiedPropertiesWithoutUndo(); // 개발 전투 씬에 퍼즐 연결 저장
            var input = PuzzleTestBuilder.BuildBoard(ui, root.transform, puzzle, PuzzleTestBuilder.BoardSize(config), new Vector2(0f, -215f), 0.58f); // 적 아래에 공통 퍼즐 보드 배치
            PuzzleTestBuilder.BuildActionPointTab(ui, root.transform, puzzle, -39f); // 실제 전투 보드의 행동력 표시
            var skills = new Button[1 + PartyFormation.PassiveSlotCount]; // 메인과 패시브 3명의 스킬 버튼
            for (var i = 0; i < skills.Length; i++) // 화면 왼쪽에 대표 스킬 네 슬롯 배치
            { // 스킬 조작 버튼 조립 시작
                var button = ui.Button($"PartySkill{i + 1}", root.transform, "", ButtonStyle.Secondary, 23f); // 대표 스킬 사용 버튼
                UIFactory.Place(button.GetComponent<RectTransform>(), new Vector2(340f, 56f), new Vector2(-638f, -114f - i * 68f)); // 보드 왼쪽 상하 배치
                skills[i] = button; // 전투 컨트롤러 참조에 추가
            } // 스킬 조작 버튼 조립 끝

            var debugPanel = ui.Card("BattleDebug", root.transform, new Vector2(370f, 332f), new Vector2(640f, -216f)); // 보드 오른쪽의 검증 조작 영역
            var debugButtons = BuildDebugButtons(ui, debugPanel); // HP·쿨타임·승패를 조정할 버튼

            var footer = ui.Card("PreviewControls", root.transform, new Vector2(1660f, 124f), new Vector2(0f, -468f)); // 하단 예고와 전투 조작 영역
            var target = ui.Text("TargetStats", footer, "예고 대상", 24f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 방어력과 저항력 안내
            UIFactory.Place(target.rectTransform, new Vector2(638f, 38f), new Vector2(-468f, 19f)); // 하단 왼쪽 대상 스탯
            var note = ui.Text("ForecastBasis", footer, "상태 효과·보호막 적용 전 예상 피해", 20f, ui.Theme.textSecondary, FontStyles.Normal, TextAlignmentOptions.MidlineLeft); // 예상 피해 수치의 적용 범위
            UIFactory.Place(note.rectTransform, new Vector2(638f, 34f), new Vector2(-468f, -21f)); // 스탯 아래 계산 기준 문구
            var three = CreateButton(ui, footer, "PreviewThree", "적 3명", -147f, 150f, ButtonStyle.Secondary); // 3명 미리보기 버튼
            var five = CreateButton(ui, footer, "PreviewFive", "적 5명", 24f, 150f, ButtonStyle.Secondary); // 5명 미리보기 버튼
            var advance = CreateButton(ui, footer, "PreviewAdvance", "카운트 -1", 233f, 224f, ButtonStyle.Primary); // 카운트와 다음 예고 조작
            var reset = CreateButton(ui, footer, "PreviewReset", "초기화", 450f, 156f, ButtonStyle.Secondary); // 현재 카운트 초기화 버튼
            var mode = CreateButton(ui, footer, "BattleMode", "전투 검증", 662f, 204f, ButtonStyle.Secondary); // 적 예고와 실제 보드 전투 모드 전환

            var panel = root.AddComponent<DevBattlePreview>(); // 개발 씬 미리보기 제어 연결
            UIFactory.Wire(panel, ("puzzle", puzzle), ("previewThree", three), ("previewFive", five), ("advance", advance), ("reset", reset), // 보드와 조작 버튼 연결
                ("debugPanel", debugPanel.gameObject), // 검증 전투일 때만 보이는 조작 영역
                ("battleMode", mode), ("battleModeLabel", mode.GetComponentInChildren<TMP_Text>()), // 전투 모드와 버튼 문구 연결
                ("advanceLabel", advance.GetComponentInChildren<TMP_Text>()), ("waveLabel", count), ("targetStatsLabel", target)); // 갱신할 버튼과 상태 글자 참조
            UIFactory.WireArray(panel, "cards", cards); // 다섯 적 카드 연결
            UIFactory.WireArray(panel, "skillButtons", skills); // 네 스킬 버튼 연결
            UIFactory.WireArray(panel, "debugButtons", debugButtons); // 검증 명령 버튼 연결
            UIFactory.Wire(input, ("cancelOverlay", PuzzleTestBuilder.BuildCancelOverlay(ui, root.transform))); // 드래그 취소 표시 연결
            UIFactory.SetLayerRecursively(root, LayerMask.NameToLayer("UI")); // 화면 전체 UI 레이어 적용
            UIFactory.SaveScene(scene); // 생성한 개발 전투 씬 저장
            Debug.Log("[BattleTestBuilder] Dev_BattleTest 화면 조립 완료"); // 배치 검증용 완료 출력
        } // 화면 조립 끝

        private static Button[] BuildDebugButtons(UIFactory ui, RectTransform parent) // 개발 검증 항목의 실제 화면 버튼 조립
        { // 검증 버튼 조립 시작
            var labels = new[] // 전투 검증 명령 순서대로 사용할 버튼 문구
            { // 검증 조작 문구 시작
                "적 1명 추가", "턴 강제 진행", // 적 배치 수와 한 턴 진행
                "메인 HP -100", "메인 HP +100", // 메인 캐릭터 체력
                "대상 HP -100", "대상 HP +100", // 현재 공격 대상 체력
                "적 카운트 -1", "적 카운트 +1", // 현재 적의 다음 행동 카운트
                "쿨타임 -1", "쿨타임 +1", // 파티 스킬의 남은 쿨타임
                "강제 패배", "강제 승리" // 실제 전투 승패 재현
            }; // 검증 조작 문구 끝
            var buttons = new Button[labels.Length]; // 씬에 저장할 검증 버튼 참조
            for (var i = 0; i < buttons.Length; i++) // 조작 항목을 두 열로 배치
            { // 단일 검증 버튼 조립 시작
                var command = (BattleDebugCommand)i; // 이 버튼에 연결할 실제 검증 명령
                var style = command == BattleDebugCommand.ForceDefeat ? ButtonStyle.Danger : ButtonStyle.Secondary; // 강제 패배 버튼 강조
                var button = ui.Button($"Debug{command}", parent, labels[i], style, 21f); // 공통 버튼 외형 적용
                UIFactory.Place(button.GetComponent<RectTransform>(), new Vector2(158f, 42f), new Vector2(i % 2 == 0 ? -87f : 87f, 129f - i / 2 * 52f)); // 조작 종류별 쌍 배치
                buttons[i] = button; // 명령 순서대로 버튼 참조 저장
            } // 단일 검증 버튼 조립 끝

            return buttons; // 개발 전투 화면에 연결할 버튼 목록
        } // 검증 버튼 조립 끝

        internal static EnemyHudView BuildEnemyCard(UIFactory ui, Transform parent, int slot) // 개발 전투와 Gameplay의 공통 적 카드 조립
        { // 적 카드 조립 시작
            var card = ui.Card($"EnemySlot{slot + 1}", parent, new Vector2(312f, 488f), Vector2.zero); // 최대 다섯 개가 들어가는 카드
            ui.Glow(card, BootUIBuilder.WithAlpha(ui.Theme.accentSecondary, 0.16f), new Vector2(252f, 158f), new Vector2(0f, 134f)); // 초상의 외곽을 보여주는 약한 빛
            var portrait = UIFactory.Image("Portrait", card, null, Color.white); // 투명 적 초상 영역
            portrait.preserveAspect = true; // 기존 초상 비율 유지
            UIFactory.Place(portrait.rectTransform, new Vector2(223f, 145f), new Vector2(0f, 141f)); // 카드 위쪽 초상 위치
            var name = ui.Text("NameLabel", card, "", 24f, ui.Theme.textPrimary, FontStyles.Bold); // 적 유형과 ID 표시
            UIFactory.Place(name.rectTransform, new Vector2(280f, 35f), new Vector2(0f, 49f)); // 초상 아래 적 이름
            var hp = ui.Text("HpLabel", card, "", 22f, ui.Theme.textPrimary); // 실제 체력 숫자
            UIFactory.Place(hp.rectTransform, new Vector2(280f, 29f), new Vector2(0f, 10f)); // 체력 게이지 위의 숫자
            var (hpBar, hpFill) = ui.Bar("HpBar", card, new Vector2(258f, 10f), ui.Theme.danger); // 체력 막대 조립
            UIFactory.Place(hpBar, new Vector2(258f, 10f), new Vector2(0f, -13f)); // 체력 막대 위치
            var timer = ui.Text("CountLabel", card, "", 20f, ui.Theme.textSecondary, FontStyles.Bold); // 남은 행동 카운트
            UIFactory.Place(timer.rectTransform, new Vector2(280f, 28f), new Vector2(0f, -40f)); // 행동 카운트 숫자의 위치
            var (actionBar, actionFill) = ui.Bar("ActionBar", card, new Vector2(258f, 9f), ui.Theme.accent); // 행동 게이지 조립
            UIFactory.Place(actionBar, new Vector2(258f, 9f), new Vector2(0f, -63f)); // 체력 아래 행동 게이지 위치

            var divider = UIFactory.Image("Divider", card, null, ui.Theme.outline); // 상태와 다음 행동 사이 구분선
            UIFactory.Place(divider.rectTransform, new Vector2(258f, 1f), new Vector2(0f, -83f)); // 행동 예고 영역 시작 표시
            var icon = UIFactory.Image("ActionIcon", card, null, Color.white); // 다음 행동 전용 아이콘
            icon.preserveAspect = true; // 기존 아이콘 비율 유지
            UIFactory.Place(icon.rectTransform, new Vector2(38f, 38f), new Vector2(-111f, -113f)); // 행동 이름 옆 아이콘
            var action = ui.Text("ActionLabel", card, "", 23f, ui.Theme.accent, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 다음 행동 이름
            UIFactory.Place(action.rectTransform, new Vector2(223f, 34f), new Vector2(25f, -113f)); // 아이콘 오른쪽 다음 행동 이름
            var target = ui.Text("TargetLabel", card, "", 19f, ui.Theme.textSecondary, FontStyles.Normal, TextAlignmentOptions.MidlineLeft); // 행동의 대상
            UIFactory.Place(target.rectTransform, new Vector2(258f, 28f), new Vector2(0f, -150f)); // 행동 이름 아래 대상
            var detail = ui.Text("DetailLabel", card, "", 20f, ui.Theme.textPrimary, FontStyles.Normal, TextAlignmentOptions.TopLeft); // 피해와 상태 효과 수치
            UIFactory.Place(detail.rectTransform, new Vector2(258f, 57f), new Vector2(0f, -198f)); // 예상 피해 또는 지속 효과 위치

            var view = card.gameObject.AddComponent<EnemyHudView>(); // 재사용하는 적 HUD 표시 컴포넌트
            var button = card.gameObject.AddComponent<Button>(); // 적 전체 카드에 대상 선택 버튼 추가
            button.targetGraphic = card.Find("Body").GetComponent<Image>(); // 카드 배경을 클릭 영역으로 사용
            button.transition = Selectable.Transition.None; // 배경 색 대신 대상 외곽선 강조
            UIFactory.Wire(view, ("portrait", portrait), ("nameLabel", name), ("hpLabel", hp), ("hpFill", hpFill), // 초상과 체력 연결
                ("countLabel", timer), ("actionFill", actionFill), ("actionIcon", icon), ("actionLabel", action), // 행동 게이지와 예고 아이콘 연결
                ("targetLabel", target), ("detailLabel", detail), ("border", card.Find("Border").GetComponent<Image>())); // 행동 정보와 대상 외곽선 연결
            return view; // 개발 씬에서 참조할 카드 반환
        } // 적 카드 조립 끝

        private static Button CreateButton(UIFactory ui, Transform parent, string name, string label, float x, float width, ButtonStyle style) // 미리보기 조작 버튼 생성
        { // 버튼 배치 시작
            var button = ui.Button(name, parent, label, style, 25f); // 공통 버튼 스타일 적용
            UIFactory.Place((RectTransform)button.transform, new Vector2(width, 56f), new Vector2(x, 0f)); // 하단 도구 줄에 배치
            return button; // 화면 동작에 연결할 버튼
        } // 버튼 배치 끝
    } // 씬 조립 끝
} // 에디터 도구 끝

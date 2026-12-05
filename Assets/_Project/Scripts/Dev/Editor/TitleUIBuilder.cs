using ProjectP.Data; // 공통 설정 문구의 Text Key 원본
using ProjectP.Title;
using ProjectP.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectP.EditorTools
{
    /// <summary>
    /// 01_Title 화면 조립. 기획서 12.3
    /// 다시 실행하면 [TitleUI]와 EventSystem을 지우고 새로 만든다. 씬에서 직접 다듬은 배치는 사라진다.
    /// </summary>
    internal static class TitleUIBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/01_Title.unity";
        private const string RootName = "[TitleUI]";

        [MenuItem("Project P/Rebuild/Title UI")]
        private static void Menu() => Build(UIFactory.Load());

        public static void RebuildCommonSettings() // 옵션 에셋을 공유하는 세 정식 씬 조립
        { // 공통 옵션 씬 조립 시작
            var ui = UIFactory.Load(); // 같은 화면 스타일 원본 사용
            Build(ui); // 타이틀에서 새 게임 전 설정
            MainHubUIBuilder.Build(ui); // 도전 입장 전 공통 설정
            GameplayUIBuilder.Build(ui); // 스테이지 진행 중 공통 설정
        } // 공통 옵션 씬 조립 끝

        public static void Build(UIFactory ui)
        {
            var scene = UIFactory.OpenScene(ScenePath);
            UIFactory.RemoveRoots(scene, RootName);
            UIFactory.CreateEventSystem();

            var theme = ui.Theme;
            var root = ui.Canvas(RootName);
            var screen = root.AddComponent<TitleScreen>();

            // 배경과 로고
            ui.Background(root.transform);
            ui.Glow(root.transform, BootUIBuilder.WithAlpha(theme.accent, 0.10f), new Vector2(1200f, 760f), new Vector2(0f, 250f));
            BootUIBuilder.GemEmblem(ui, root.transform, 84f, 124f, 400f, arc: 24f);

            var logo = ui.Text("Logo", root.transform, "PROJECT P", 140f, theme.textPrimary, FontStyles.Bold);
            logo.characterSpacing = 6f;
            UIFactory.Place(logo.rectTransform, new Vector2(1400f, 170f), new Vector2(0f, 250f));

            var subtitle = ui.Text("Subtitle", root.transform, "보석 연결 퍼즐 · 턴제 전략 RPG", 34f, theme.textSecondary);
            UIFactory.Place(subtitle.rectTransform, new Vector2(1000f, 48f), new Vector2(0f, 150f));

            var accentLine = UIFactory.Image("AccentLine", root.transform, theme.rounded, theme.accent, sliced: true);
            accentLine.pixelsPerUnitMultiplier = 4f;
            UIFactory.Place(accentLine.rectTransform, new Vector2(120f, 6f), new Vector2(0f, 108f));

            // 메뉴
            var menu = UIFactory.Rect("Menu", root.transform);
            UIFactory.Place(menu, new Vector2(440f, 88f * 4f + 20f * 3f), new Vector2(0f, -190f));
            UIFactory.Column(menu, 20f);

            var newGame = MenuButton(ui, menu, "NewGameButton", "새 게임", ButtonStyle.Primary);
            var continueGame = MenuButton(ui, menu, "ContinueButton", "이어하기", ButtonStyle.Secondary);
            var settingsButton = MenuButton(ui, menu, "SettingsButton", "설정", ButtonStyle.Secondary);
            var quit = MenuButton(ui, menu, "QuitButton", "게임 종료", ButtonStyle.Secondary);

            var version = ui.Text("Version", root.transform, "v0.1.0 · 프로토타입", 24f, theme.textSecondary,
                alignment: TextAlignmentOptions.BottomRight);
            UIFactory.Anchor(version.rectTransform, new Vector2(1f, 0f), new Vector2(500f, 40f), new Vector2(-40f, 32f));

            var dialog = BuildConfirmDialog(ui, root.transform);
            var settingsPanel = BuildSettingsPanel(ui, root.transform);

            UIFactory.Wire(screen,
                ("newGameButton", newGame),
                ("continueButton", continueGame),
                ("settingsButton", settingsButton),
                ("quitButton", quit),
                ("confirmDialog", dialog),
                ("settingsPanel", settingsPanel));

            dialog.gameObject.SetActive(false);
            UIFactory.SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
            UIFactory.SaveScene(scene);
            Debug.Log("[TitleUIBuilder] 01_Title 화면 조립 완료");
        }

        private static Button MenuButton(UIFactory ui, Transform parent, string name, string label, ButtonStyle style)
        {
            var button = ui.Button(name, parent, label, style, 38f);
            ((RectTransform)button.transform).sizeDelta = new Vector2(440f, 88f);
            return button;
        }

        private static ConfirmDialog BuildConfirmDialog(UIFactory ui, Transform parent)
        {
            var dim = ui.Dim("ConfirmDialog", parent);
            var dialog = dim.gameObject.AddComponent<ConfirmDialog>();

            var card = ui.Card("Card", dim.transform, new Vector2(760f, 380f), Vector2.zero);

            var title = ui.Text("Title", card, "확인", 40f, ui.Theme.textPrimary, FontStyles.Bold);
            UIFactory.AnchorTop(title.rectTransform, new Vector2(680f, 52f), 40f);

            var message = ui.Text("Message", card, "", 34f, ui.Theme.textSecondary);
            UIFactory.AnchorTop(message.rectTransform, new Vector2(680f, 120f), 110f);

            var buttons = UIFactory.Rect("Buttons", card);
            UIFactory.AnchorBottom(buttons, new Vector2(600f, 88f), 40f);
            UIFactory.Row(buttons, 24f);

            var no = ui.Button("NoButton", buttons, "아니오", ButtonStyle.Secondary, 34f);
            ((RectTransform)no.transform).sizeDelta = new Vector2(288f, 84f);
            var yes = ui.Button("YesButton", buttons, "예", ButtonStyle.Danger, 34f);
            ((RectTransform)yes.transform).sizeDelta = new Vector2(288f, 84f);

            UIFactory.Wire(dialog, ("messageText", message), ("yesButton", yes), ("noButton", no));
            return dialog;
        }

        internal static SettingsPanel BuildSettingsPanel(UIFactory ui, Transform parent) // 타이틀과 스테이지의 공통 설정창 조립
        {
            var theme = ui.Theme;
            var dim = ui.Dim("SettingsPanel", parent);
            var panel = dim.gameObject.AddComponent<SettingsPanel>();

            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset"); // 실제 한국어 Text Key 카탈로그
            var card = ui.Card("Card", dim.transform, new Vector2(1060f, 838f), Vector2.zero); // 사운드와 기타 설정이 들어가는 카드

            var header = ui.Text("Header", card, database.GetUiText("OPTIONS_TITLE"), 48f, theme.textPrimary, FontStyles.Bold); // 화면 제목의 키 연결
            UIFactory.AnchorTop(header.rectTransform, new Vector2(920f, 60f), 30f); // 설정 제목 상단 위치

            var section = ui.Text("Section", card, database.GetUiText("OPTIONS_SOUND"), 26f, theme.accent, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 사운드 설정 제목
            UIFactory.AnchorTop(section.rectTransform, new Vector2(760f, 36f), 105f); // 볼륨 항목 위 위치
            ui.Divider(card, 760f, 148f); // 볼륨과 메뉴 이름의 구분선

            var rows = UIFactory.Rect("Rows", card);
            UIFactory.AnchorTop(rows, new Vector2(760f, 64f * 3f + 10f * 2f), 153f); // 세 볼륨 입력의 높이
            UIFactory.Column(rows, 10f); // 각 볼륨 조작의 간격

            var (master, masterValue) = VolumeRow(ui, rows, "Master", database.GetUiText("OPTIONS_MASTER")); // 마스터 볼륨 조작
            var (bgm, bgmValue) = VolumeRow(ui, rows, "Bgm", database.GetUiText("OPTIONS_BGM")); // 배경음 볼륨 조작
            var (sfx, sfxValue) = VolumeRow(ui, rows, "Sfx", database.GetUiText("OPTIONS_SFX")); // 효과음 볼륨 조작

            AddSettingsHeading(ui, card, database.GetUiText("OPTIONS_GRAPHICS"), new Vector2(-322f, -10f)); // 그래픽 옵션 범주
            AddSettingsHeading(ui, card, database.GetUiText("OPTIONS_GAMEPLAY"), new Vector2(0f, -10f)); // 게임 플레이와 접근성 범주
            AddSettingsHeading(ui, card, database.GetUiText("OPTIONS_INPUT"), new Vector2(322f, -10f)); // 입력 옵션 범주
            var display = AddOptionButton(ui, card, "SettingsDisplayMode", new Vector2(-322f, -68f)); // 창 모드 설정 조작
            var motion = AddOptionButton(ui, card, "SettingsReduceMotion", new Vector2(0f, -68f)); // 보드 연출 줄이기 조작
            var tutorial = AddOptionButton(ui, card, "SettingsAutoTutorial", new Vector2(0f, -128f)); // 자동 조작 안내 설정
            var rightClick = AddOptionButton(ui, card, "SettingsRightClick", new Vector2(322f, -68f)); // 우클릭 취소 설정
            var keys = ui.Text("InputKeys", card, database.GetUiText("OPTIONS_KEYS"), 20f, theme.textSecondary); // 사용 가능한 기본 PC 조작 표시
            UIFactory.Place(keys.rectTransform, new Vector2(300f, 48f), new Vector2(322f, -128f)); // 입력 버튼 아래 단축키 표시
            var language = ui.Text("SettingsLanguage", card, database.GetUiText("OPTIONS_LANGUAGE"), 22f, theme.textSecondary); // 현재 제공 언어 표시
            UIFactory.Place(language.rectTransform, new Vector2(560f, 44f), new Vector2(0f, -215f)); // 옵션 하단 언어 위치
            var close = ui.Button("CloseButton", card, database.GetUiText("OPTIONS_CLOSE"), ButtonStyle.Primary, 32f); // 공통 설정 닫기 조작
            UIFactory.Place((RectTransform)close.transform, new Vector2(265f, 68f), new Vector2(0f, -298f)); // 설정 확인 위치
            var error = ui.Text("SettingsError", card, "", 20f, theme.danger); // 파일 쓰기 실패의 실제 표시
            UIFactory.Place(error.rectTransform, new Vector2(790f, 42f), new Vector2(0f, -363f)); // 화면을 닫기 전 재시도 안내 위치

            UIFactory.Wire(panel,
                ("masterSlider", master), ("bgmSlider", bgm), ("sfxSlider", sfx),
                ("masterValueText", masterValue), ("bgmValueText", bgmValue), ("sfxValueText", sfxValue),
                ("closeButton", close), ("displayMode", display), ("reduceMotion", motion), // 그래픽과 접근성 조작 연결
                ("autoTutorial", tutorial), ("rightClick", rightClick), ("errorLabel", error)); // 조작 안내와 파일 쓰기 피드백 연결
            dim.gameObject.SetActive(false); // 모든 씬에서 버튼으로 열기 전 설정 창 감춤
            return panel;
        }

        private static void AddSettingsHeading(UIFactory ui, Transform parent, string label, Vector2 position) // 범주와 해당 열의 옵션들을 같은 위치에 정렬
        { // 설정 범주 표시 시작
            var heading = ui.Text("OptionGroup", parent, label, 24f, ui.Theme.accent, FontStyles.Bold); // 설정 범주 제목
            UIFactory.Place(heading.rectTransform, new Vector2(300f, 44f), position); // 지정된 설정 범주의 위치
        } // 설정 범주 표시 끝

        private static Button AddOptionButton(UIFactory ui, Transform parent, string name, Vector2 position) // 실제 적용할 설정값의 버튼
        { // 설정 버튼 조립 시작
            var button = ui.Button(name, parent, "", ButtonStyle.Secondary, 22f); // 문구를 현재 적용 상태로 갱신할 버튼
            UIFactory.Place((RectTransform)button.transform, new Vector2(284f, 49f), position); // 같은 열의 설정 조작 크기 적용
            return button; // 설정 패널에 연결할 조작 참조
        } // 설정 버튼 조립 끝

        private static (Slider slider, TMP_Text value) VolumeRow(UIFactory ui, Transform parent, string name, string label)
        {
            var row = UIFactory.Rect(name + "Row", parent);
            row.sizeDelta = new Vector2(760f, 64f);
            UIFactory.Row(row, 24f, TextAnchor.MiddleLeft);

            var labelText = ui.Text("Label", row, label, 30f, ui.Theme.textPrimary, alignment: TextAlignmentOptions.MidlineLeft);
            labelText.rectTransform.sizeDelta = new Vector2(220f, 64f);

            var slider = ui.Slider("Slider", row, new Vector2(400f, 36f));

            var value = ui.Text("Value", row, "0", 30f, ui.Theme.accent, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
            value.rectTransform.sizeDelta = new Vector2(92f, 64f);

            return (slider, value);
        }
    }
}

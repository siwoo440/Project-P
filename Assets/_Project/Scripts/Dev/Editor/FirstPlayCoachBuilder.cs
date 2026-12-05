using ProjectP.UI; // 실제 화면의 리아 안내 컴포넌트
using TMPro; // 단계 제목과 대사 서식
using UnityEditor; // 기존 초상화와 손 그림의 에셋 조회
using UnityEngine; // 화면 좌표, 색과 레이캐스트
using UnityEngine.UI; // 초상의 원형 마스크와 버튼

namespace ProjectP.EditorTools // 첫 플레이 장면 조립 영역
{ // 안내 조립 시작
    internal static class FirstPlayCoachBuilder // 허브·Gameplay가 사용하는 동일한 안내 조립
    { // 말풍선 조립 시작
        public static FirstPlayCoach Build(UIFactory ui, RectTransform root, bool hub = false) // 리아·손·가림막과 다시 보기 연결
        { // 튜토리얼 조립 시작
            var overlay = UIFactory.Rect("FirstPlayOverlay", root); // 안내 전체의 중심 좌표
            UIFactory.Stretch(overlay); // 화면 크기를 따라 배치
            var coach = overlay.gameObject.AddComponent<FirstPlayCoach>(); // 대사와 시범을 움직일 실제 조작
            var layer = UIFactory.Rect("FirstPlayLayer", overlay); // 힌트가 있을 때만 표시할 UI 그룹
            UIFactory.Stretch(layer); // 화면 전체의 밝기와 안내 위치 확보
            var shades = new RectTransform[4]; // 입력을 받지 않는 네 방향의 가림막
            for (var index = 0; index < shades.Length; index++) // 목표 바깥쪽의 가림막 생성
            { // 가림막 생성 시작
                var shade = UIFactory.Image($"FirstPlayShade{index}", layer, null, new Color32(8, 14, 28, 76)); // 게임을 읽을 수 있는 은은한 그늘
                UIFactory.Place(shade.rectTransform, Vector2.zero, Vector2.zero); // 현재 목표에 맞춰 갱신할 영역
                shades[index] = shade.rectTransform; // 실제 깔리는 그늘 위치 참조
            } // 가림막 생성 끝
            var focus = UIFactory.Image("FirstPlayFocus", layer, ui.Theme.roundedOutline, new Color32(255, 211, 112, 255), sliced: true); // 목표의 클릭 영역을 따르는 금빛 테두리
            UIFactory.Place(focus.rectTransform, Vector2.zero, Vector2.zero); // 안내 대상에 따라 바뀌는 사각형
            var panel = ui.Card("FirstPlayGuide", layer, new Vector2(696f, 210f), new Vector2(-522f, 363f), new Color32(16, 27, 45, 250)); // 화면 왼쪽 위 리아 말풍선
            panel.Find("Body").GetComponent<Image>().raycastTarget = false; // 말풍선 뒤쪽의 보석이나 버튼 입력 허용
            panel.Find("Border").GetComponent<Image>().color = new Color32(216, 178, 97, 255); // 기존 게임 시안의 금빛 말풍선 테두리
            var badge = UIFactory.Image("FirstPlayPortraitEdge", panel, ui.Theme.circle, new Color32(230, 190, 110, 255)); // 리아 원형 초상의 금색 가장자리
            UIFactory.Place(badge.rectTransform, new Vector2(100f, 100f), new Vector2(-283f, 15f)); // 말풍선 왼쪽의 안내 캐릭터
            var mask = UIFactory.Image("FirstPlayPortraitMask", badge.transform, ui.Theme.circle, Color.white); // 기존 초상을 원형으로 표시할 마스크
            UIFactory.Place(mask.rectTransform, new Vector2(92f, 92f), Vector2.zero); // 테두리 안쪽의 실제 원형 크기
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false; // 원형 마스크 바탕 숨김
            var artwork = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Sprites/Characters/CH005_HudPortrait.png"); // 기존 리아 초상화 원본
            var portrait = UIFactory.Image("FirstPlayLia", mask.transform, artwork, Color.white); // 실제 리아 초상 연결
            UIFactory.Stretch(portrait.rectTransform); // 원형 마스크 전체에 초상 맞춤
            var name = ui.Text("FirstPlaySpeaker", panel, "리아", 23f, ui.Theme.accent, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 말하는 캐릭터 이름표
            UIFactory.Place(name.rectTransform, new Vector2(82f, 38f), new Vector2(-176f, 63f)); // 초상 오른쪽의 이름
            var title = ui.Text("FirstPlayTitle", panel, "", 26f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 다음에 해야 할 단계 제목
            UIFactory.Place(title.rectTransform, new Vector2(401f, 38f), new Vector2(77f, 63f)); // 리아 이름 오른쪽의 안내 제목
            var text = ui.Text("FirstPlayDialogue", panel, "", 24f, ui.Theme.textPrimary, FontStyles.Normal, TextAlignmentOptions.TopLeft); // 실제 한국어 대사
            UIFactory.Place(text.rectTransform, new Vector2(527f, 82f), new Vector2(44f, 3f)); // 손과 주요 입력을 가리지 않는 안내 문구
            text.enableAutoSizing = true; // 긴 튜토리얼 문구의 줄바꿈 크기 조절
            text.fontSizeMin = 19f; // 말풍선 본문의 읽기 크기 하한
            text.fontSizeMax = 24f; // 짧은 안내 본문의 기본 크기
            var next = BuildButton(ui, panel, "FirstPlayNext", "다음", new Vector2(104f, -70f)); // 첫 인사 대사 확인
            var skip = BuildButton(ui, panel, "FirstPlaySkip", "건너뛰기", new Vector2(247f, -70f)); // 화면만 숨기는 건너뛰기
            var handArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Generated/tutorial_hand_pointer.png"); // 사용자가 지정한 투명 손 그림
            var hand = UIFactory.Image("FirstPlayHand", layer, handArt, Color.white); // 화면에서 실제로 움직이는 손
            hand.preserveAspect = true; // 손 모양의 원래 비율 유지
            UIFactory.Place(hand.rectTransform, new Vector2(146f, 146f), Vector2.zero); // 현재 조작 위치로 이동할 시범 이미지
            var reopen = hub ? BuildButton(ui, overlay, "FirstPlayReopen", "조작 안내", Vector2.zero) : null; // 허브에서 숨긴 안내를 다시 여는 조작
            if (reopen != null) UIFactory.Anchor((RectTransform)reopen.transform, Vector2.one, new Vector2(155f, 47f), new Vector2(-132f, -31f)); // 허브 물음표의 왼쪽 고정 자리
            if (reopen != null) reopen.gameObject.SetActive(false); // 다시 보기가 필요할 때까지 숨김
            UIFactory.Wire(coach, ("canvas", overlay), ("layer", layer), ("panel", panel), ("title", title), ("dialogue", text), // 말풍선과 화면 좌표 연결
                ("hand", hand.rectTransform), ("focus", focus.rectTransform), ("next", next), ("skip", skip), ("reopen", reopen)); // 손 시범과 조작 버튼 연결
            UIFactory.WireArray(coach, "shades", shades); // 네 방향 가림막 연결
            layer.gameObject.SetActive(false); // 실제 새 게임 조작을 받기 전까지 숨김
            return coach; // 허브 또는 Gameplay에 연결할 안내 컴포넌트
        } // 튜토리얼 조립 끝

        private static Button BuildButton(UIFactory ui, Transform parent, string name, string label, Vector2 position) // 작고 분명한 안내 버튼
        { // 안내 버튼 조립 시작
            var button = ui.Button(name, parent, label, ButtonStyle.Secondary, 19f); // 게임 공통 테마의 확인 버튼
            UIFactory.Place((RectTransform)button.transform, new Vector2(128f, 39f), position); // 말풍선 하단의 실제 클릭 위치
            return button; // 안내 동작과 연결할 버튼
        } // 안내 버튼 조립 끝
    } // 말풍선 조립 끝
} // 안내 조립 영역 끝

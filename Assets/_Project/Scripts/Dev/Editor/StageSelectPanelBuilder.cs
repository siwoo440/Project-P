using ProjectP.Data; // 행성 카드 수와 카탈로그 순서
using ProjectP.MainHub; // 정식 스테이지 선택 동작
using TMPro; // 챕터·보상·편성 확인 문구
using UnityEngine; // 버튼과 글자의 화면 위치
using UnityEngine.UI; // 실제 스테이지 선택 버튼과 목록 배치

namespace ProjectP.EditorTools // MainHub의 스테이지 선택 화면 조립
{ // 스테이지 선택 도구 영역 시작
    internal static class StageSelectPanelBuilder // 스테이지 목록과 입장 확인 UI 조립
    { // 스테이지 화면 조립 시작
        private static readonly Color32 PanelColor = new Color32(9, 23, 38, 235); // 우주선 배경 위의 짙은 남색 패널

        public static StageSelectPanel Build(UIFactory ui, RectTransform parent) // 같은 허브 씬에 선택과 편성 확인 배치
        { // 스테이지 선택 UI 구성 시작
            var gateway = BuildGateway(ui, parent, out var planets, out var campaign); // 첫 화면의 여덟 행성과 기존 캠페인
            var browser = UIFactory.Rect("StageBrowser", parent); // 선택한 행성 또는 챕터의 상세 화면
            UIFactory.Stretch(browser); // 허브 본문 영역에 목록 배치
            var back = ButtonAt(ui, browser, "PlanetBack", "← 행성 선택", new Vector2(-624f, 355f), new Vector2(244f, 58f)); // 행성 선택으로 돌아가기
            var chapter = TextAt(ui, browser, "StageChapter", "", new Vector2(-80f, 355f), new Vector2(760f, 65f), 36f); // 선택한 행성 이름 또는 기존 챕터 이름
            chapter.fontStyle = FontStyles.Bold; // 선택한 목적지의 제목 강조
            var previous = ButtonAt(ui, browser, "StagePrevChapter", "이전 챕터", new Vector2(486f, 355f), new Vector2(158f, 54f)); // 기존 캠페인의 이전 챕터
            var next = ButtonAt(ui, browser, "StageNextChapter", "다음 챕터", new Vector2(665f, 355f), new Vector2(158f, 54f)); // 기존 캠페인의 다음 챕터
            var catalog = ui.Card("StageCatalog", browser, new Vector2(864f, 670f), new Vector2(-320f, -23f), PanelColor); // 최대 열 개의 스테이지 스크롤 목록
            var scroll = BuildStageList(ui, catalog, out var template); // 기존 챕터와 행성에서 공용으로 쓸 행 템플릿

            var detail = ui.Card("StageInformation", browser, new Vector2(608f, 670f), new Vector2(438f, -23f), PanelColor); // 선택한 스테이지의 미리보기와 보상
            var art = BuildArtwork(detail, "StageArtwork", new Vector2(554f, 208f), new Vector2(0f, 198f)); // 상세 정보 위에 보이는 실제 스테이지 배경
            var stage = TextAt(ui, detail, "StageDetails", "스테이지를 선택하세요.", new Vector2(0f, 43f), new Vector2(540f, 79f), 26f); // 이름과 권장 레벨 및 방 수
            stage.fontStyle = FontStyles.Bold; // 미리보기 아래 도전 정보 강조
            ui.Divider(detail, 540f, 340f); // 단계 정보와 클리어 보상의 구분선
            var reward = TextAt(ui, detail, "StageRewardDetails", "", new Vector2(0f, -80f), new Vector2(540f, 100f), 22f); // 실제 클리어 보상과 최초 보상
            var review = ButtonAt(ui, detail, "StageReview", "입장 전 편성 확인", new Vector2(0f, -228f), new Vector2(540f, 64f), ButtonStyle.Primary); // 선택 스테이지의 편성 확인 열기
            var feedback = TextAt(ui, detail, "StageSelectFeedback", "", new Vector2(0f, -286f), new Vector2(540f, 38f), 20f); // 스테이지 잠금의 현재 사유

            var confirmation = ui.Dim("StageConfirmPanel", browser); // 입장 확인 동안 뒤쪽 탐색 입력 차단
            UIFactory.Place(confirmation.rectTransform, UIFactory.ReferenceResolution, -parent.anchoredPosition); // 화면 전체를 덮는 확인 배경
            var confirmCard = ui.Card("EntryCard", confirmation.transform, new Vector2(930f, 492f), Vector2.zero, PanelColor); // 중앙의 최종 입장 대화 상자
            var confirmTitle = TextAt(ui, confirmCard, "EntryTitle", "스테이지 입장 확인", new Vector2(0f, 189f), new Vector2(790f, 58f), 42f); // 현재 조작의 창 제목
            confirmTitle.fontStyle = FontStyles.Bold; // 최종 입장 제목 강조
            var confirmStage = TextAt(ui, confirmCard, "StageConfirmDetails", "", new Vector2(0f, 112f), new Vector2(790f, 72f), 27f); // 확인 대상과 권장 정보
            ui.Divider(confirmCard, 790f, 186f); // 도전과 편성 정보 구분선
            var party = TextAt(ui, confirmCard, "StagePartyReview", "", new Vector2(0f, -6f), new Vector2(790f, 88f), 27f); // 현재 확정 파티의 실제 역할
            var confirmFeedback = TextAt(ui, confirmCard, "StageConfirmFeedback", "", new Vector2(0f, -89f), new Vector2(790f, 42f), 21f); // 실제 입장 결과와 오류 표시
            var cancel = ButtonAt(ui, confirmCard, "StageCancelReview", "돌아가기", new Vector2(-177f, -161f), new Vector2(300f, 62f)); // 상세 보기로 돌아가기
            var enter = ButtonAt(ui, confirmCard, "StageEnter", "스테이지 입장", new Vector2(177f, -161f), new Vector2(300f, 62f), ButtonStyle.Primary); // 새 스테이지 세션 확정
            cancel.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = enter }; // 확인 창 내부에서 입장 버튼으로 키보드 이동
            enter.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = cancel }; // 확인 창 내부에서 취소 버튼으로 키보드 이동
            confirmation.gameObject.SetActive(false); // 편성 확인 요청 전 모달 숨김
            browser.gameObject.SetActive(false); // 행성을 고르기 전 목록 숨김

            var view = parent.gameObject.AddComponent<StageSelectPanel>(); // 실제 메인 허브 탐색과 스테이지 시작 연결
            UIFactory.Wire(view, ("planetGateway", gateway.gameObject), ("campaign", campaign), ("stageBrowser", browser.gameObject), ("planetBack", back)); // 행성 선택과 스테이지 목록 사이 연결
            UIFactory.WireArray(view, "planetChoices", planets); // 카탈로그 순서대로 놓인 여덟 행성 선택
            UIFactory.Wire(view, ("stageScroll", scroll), ("stageArtwork", art), ("confirmStage", confirmStage), ("confirmFeedback", confirmFeedback)); // 목록 스크롤과 상세 및 확인 문구 연결
            UIFactory.Wire(view, ("chapterTitle", chapter), ("previousChapter", previous), ("nextChapter", next), ("stageTemplate", template), // 카탈로그와 챕터 이동
                ("stageDetails", stage), ("rewardDetails", reward), ("review", review), ("reviewPanel", confirmation.gameObject), // 상세 정보와 편성 확인
                ("partyReview", party), ("cancel", cancel), ("enter", enter), ("feedback", feedback)); // 편성 확인에서 입장하는 조작
            return view; // 허브의 공통 입장 흐름을 연결할 패널
        } // 스테이지 선택 UI 구성 끝

        private static RectTransform BuildGateway(UIFactory ui, RectTransform parent, out Button[] planets, out Button campaign) // 중앙 항로를 따라 배치한 행성 지도 조립
        { // 행성 선택 화면 조립 시작
            var gateway = UIFactory.Rect("PlanetGateway", parent); // 행성 선택 첫 화면
            UIFactory.Stretch(gateway); // 허브 본문 전체의 행성 배치 영역
            var title = TextAt(ui, gateway, "PlanetGatewayTitle", "행성 선택", new Vector2(-391f, 385f), new Vector2(710f, 70f), 52f); // 첫 행성 위에 여백을 둔 탐색 화면 제목
            title.fontStyle = FontStyles.Bold; // 배경 위에서 읽히는 큰 화면 제목
            campaign = ButtonAt(ui, gateway, "PlanetCampaign", "기존 캠페인 →", new Vector2(605f, 385f), new Vector2(282f, 57f)); // 화면 제목과 같은 높이의 캠페인 입구
            var heights = new[] { 204f, -188f, 155f, -225f, 197f, -175f, 184f, -218f }; // 중앙 항로와 행성 설명 사이에 여백을 둔 높이
            var routeHeights = new[] { -38f, -35f, -26f, -14f, 2f, 15f, 23f, 28f }; // 성운을 따라 완만히 올라가는 항로 좌표
            var previous = new Vector2(-745f, -38f); // 지도 왼쪽의 항로 시작점
            planets = new Button[PlanetData.Count]; // 카탈로그 순서에 대응하는 행성 버튼 수
            for (var i = 0; i < planets.Length; i++) // 항로의 왼쪽부터 오른쪽으로 조립
            { // 개별 행성 버튼 조립 시작
                var point = new Vector2(-600f + 168f * i, routeHeights[i]); // 항로와 행성의 공통 가로 위치
                DrawRouteSegment(gateway, previous, point); // 이전 지점에서 이어지는 중앙 항로
                previous = point; // 항로의 다음 구간 시작점
                var waypoint = UIFactory.Image($"Waypoint{i + 1:00}", gateway, ui.Theme.circle, new Color32(205, 231, 255, 228)); // 항로 위에 빛나는 행성 지점
                UIFactory.Place(waypoint.rectTransform, new Vector2(9f, 9f), point); // 중앙 항로의 지점 표시 위치
                var position = new Vector2(point.x, heights[i]); // 항로 위아래의 실제 행성 중심
                planets[i] = BuildPlanetNode(ui, gateway, i, position); // 허브가 갱신할 독립 행성 버튼
            } // 개별 행성 버튼 조립 끝
            DrawRouteSegment(gateway, previous, new Vector2(745f, 26f)); // 지도 오른쪽으로 열린 항로 끝
            return gateway; // 행성 선택 화면의 활성 상태 연결
        } // 행성 선택 화면 조립 끝

        private static void DrawRouteSegment(Transform parent, Vector2 from, Vector2 to) // 행성 지도에서 중앙 항로의 한 구간 그리기
        { // 항로 구간 조립 시작
            var direction = to - from; // 구간의 길이와 각도 계산 기준
            var line = UIFactory.Image("PlanetRoute", parent, null, new Color32(153, 201, 246, 148)); // 성운 위에 보이는 푸른 항로
            UIFactory.Place(line.rectTransform, new Vector2(direction.magnitude, 2f), (from + to) * 0.5f); // 두 항로 지점 사이와 중간 위치
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg); // 연속 구간의 기울기
        } // 항로 구간 조립 끝

        private static Button BuildPlanetNode(UIFactory ui, Transform parent, int index, Vector2 position) // 행성 그림과 이름을 담는 선택 지점 조립
        { // 행성 지점 조립 시작
            var hitbox = UIFactory.Image($"PlanetChoice{index + 1:00}", parent, null, Color.clear, raycast: true); // 카드 테두리 없는 클릭 범위
            hitbox.canvasRenderer.cullTransparentMesh = false; // 투명 영역의 클릭 감지 유지
            UIFactory.Place(hitbox.rectTransform, new Vector2(300f, 292f), position); // 원형 행성과 설명을 모두 포함하는 범위
            var button = hitbox.gameObject.AddComponent<Button>(); // 행성의 마우스와 키보드 선택 입력
            var highlight = UIFactory.Image("FocusHalo", hitbox.transform, ui.Theme.circle, new Color32(141, 199, 244, 255)); // 행성 주위 선택 강조
            UIFactory.Place(highlight.rectTransform, new Vector2(218f, 218f), new Vector2(0f, 33f)); // 행성보다 조금 큰 선택 강조 범위
            button.targetGraphic = highlight; // 마우스와 키보드 선택 시 밝아지는 영역
            button.colors = new ColorBlock // 행성 지점의 입력 상태별 밝기
            { // 강조 상태 값 시작
                normalColor = new Color(1f, 1f, 1f, 0.08f), // 평소 행성 주위의 옅은 빛
                highlightedColor = new Color(1f, 1f, 1f, 0.32f), // 마우스가 가리킨 행성의 밝기
                pressedColor = new Color(1f, 1f, 1f, 0.46f), // 누르는 동안의 행성 강조
                selectedColor = new Color(1f, 1f, 1f, 0.32f), // 키보드에서 선택한 행성의 밝기
                disabledColor = Color.clear, // 선택할 수 없는 행성의 강조 숨김
                colorMultiplier = 1f, // 이미지 원본 색의 밝기 배율
                fadeDuration = 0.13f // 행성 강조의 전환 시간
            }; // 강조 상태 값 끝
            var portrait = UIFactory.Image("Portrait", hitbox.transform, null, Color.white); // 카탈로그의 실제 행성 그림
            UIFactory.Place(portrait.rectTransform, new Vector2(214f, 214f), new Vector2(0f, 33f)); // 안내 글자 위의 행성
            portrait.preserveAspect = true; // 행성 원본의 비율 유지
            portrait.enabled = false; // 카탈로그 연결 전 빈 이미지 숨김
            var label = TextAt(ui, hitbox.transform, "Label", "", new Vector2(0f, -78f), new Vector2(290f, 42f), 29f, TextAlignmentOptions.Center); // 행성 이름 자리
            label.fontStyle = FontStyles.Bold; // 배경에서 분명하게 보이는 행성 이름
            TextAt(ui, hitbox.transform, "Theme", "", new Vector2(0f, -108f), new Vector2(290f, 27f), 20f, TextAlignmentOptions.Center).color = new Color32(207, 221, 244, 255); // 각 행성을 구분하는 환경
            TextAt(ui, hitbox.transform, "Progress", "", new Vector2(0f, -133f), new Vector2(280f, 25f), 18f, TextAlignmentOptions.Center).color = ui.Theme.accent; // 행성별 스테이지 클리어 수
            return button; // 행성 선택과 실제 카탈로그 연결 대상
        } // 행성 지점 조립 끝

        private static ScrollRect BuildStageList(UIFactory ui, RectTransform catalog, out Button template) // 마스크와 스크롤 막대를 갖춘 목록 조립
        { // 스테이지 목록 본문 배치 시작
            var viewport = UIFactory.Image("StageListViewport", catalog, null, Color.clear, raycast: true).rectTransform; // 마우스 휠과 드래그가 들어오는 범위
            UIFactory.Place(viewport, new Vector2(806f, 620f), new Vector2(-10f, 0f)); // 최대 열 개 사이에서 약 다섯 개를 보여 주는 높이
            viewport.gameObject.AddComponent<RectMask2D>(); // 화면 밖의 스테이지 카드 가리기
            var list = UIFactory.Rect("StageChoiceList", viewport); // 행성과 챕터가 공유하는 실제 목록
            list.anchorMin = new Vector2(0f, 1f); // 뷰포트 위쪽 왼쪽 기준
            list.anchorMax = new Vector2(1f, 1f); // 목록 너비의 뷰포트 맞춤
            list.pivot = new Vector2(0.5f, 1f); // 첫 행 위쪽 기준으로 높이 계산
            list.sizeDelta = Vector2.zero; // 실제 목록 데이터만큼 높이 확장
            list.anchoredPosition = Vector2.zero; // 목록을 첫 스테이지부터 표시
            UIFactory.Column(list, 13f, TextAnchor.UpperCenter); // 스테이지 순서의 세로 카드 배치
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize; // 활성 카드 수에 맞는 스크롤 길이
            template = ButtonAt(ui, list, "StageChoiceTemplate", "", Vector2.zero, new Vector2(784f, 106f)); // 실제 스테이지마다 복제할 목록 카드
            StyleCardButton(ui, template); // 배경 미리보기와 정렬되는 스테이지 카드 바탕
            var name = template.transform.Find("Label").GetComponent<TMP_Text>(); // 선택한 스테이지 순번과 상태 문구
            name.alignment = TextAlignmentOptions.MidlineLeft; // 미리보기 오른쪽에 왼쪽 정렬
            name.fontSize = 26f; // 첫눈에 읽는 스테이지 이름 크기
            UIFactory.Place(name.rectTransform, new Vector2(531f, 40f), new Vector2(84.5f, 13f)); // 스테이지 그림과 이름 사이 여백
            var thumbnail = UIFactory.Image("Thumbnail", template.transform, null, Color.white); // 전투 배경의 짧은 미리보기
            UIFactory.Place(thumbnail.rectTransform, new Vector2(167f, 84f), new Vector2(-291f, 0f)); // 카드 왼쪽의 스테이지 그림
            thumbnail.preserveAspect = true; // 전투 그림의 원본 종횡비 유지
            thumbnail.enabled = false; // 실제 그림을 연결할 때까지 숨김
            TextAt(ui, template.transform, "Recommended", "", new Vector2(84.5f, -20f), new Vector2(531f, 28f), 18f).color = ui.Theme.textSecondary; // 목록에서도 확인하는 권장 레벨
            template.gameObject.SetActive(false); // 템플릿은 스크롤 목록에 표시하지 않는 상태

            var track = UIFactory.Image("StageScrollBar", catalog, ui.Theme.rounded, ui.Theme.surfaceRaised, sliced: true, raycast: true); // 더 많은 스테이지를 찾는 스크롤 막대
            UIFactory.Place(track.rectTransform, new Vector2(9f, 620f), new Vector2(407f, 0f)); // 카드 목록 바깥쪽의 세로 트랙
            var handle = UIFactory.Image("Handle", track.transform, ui.Theme.rounded, ui.Theme.accent, sliced: true, raycast: true); // 드래그할 수 있는 현재 위치 표시
            UIFactory.Stretch(handle.rectTransform); // 스크롤 위치와 길이에 맞춘 핸들
            var bar = track.gameObject.AddComponent<Scrollbar>(); // 세로 목록에 연결할 스크롤 부품
            bar.direction = Scrollbar.Direction.BottomToTop; // 목록 맨 위가 1인 정규화 위치
            bar.handleRect = handle.rectTransform; // 스크롤 위치를 표시하는 그림 연결
            bar.targetGraphic = handle; // 핸들에 조작의 색상 변화 표시
            var scroll = viewport.gameObject.AddComponent<ScrollRect>(); // 열 개 스테이지의 실제 스크롤
            scroll.viewport = viewport; // 보이는 영역과 위치 범위 연결
            scroll.content = list; // 스크롤되는 행 목록 연결
            scroll.horizontal = false; // 스테이지의 가로로 움직이는 입력 제외
            scroll.movementType = ScrollRect.MovementType.Clamped; // 목록 시작과 끝에서 멈추는 스크롤
            scroll.scrollSensitivity = 96f; // 휠 입력마다 약 한 행 이동
            scroll.verticalScrollbar = bar; // 행 순번 위치 표시와 드래그 연결
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide; // 다섯 챕터 스테이지가 이미 보이면 막대 숨김
            return scroll; // 런타임 목록의 초기 위치 갱신에 사용할 참조
        } // 스테이지 목록 본문 배치 끝

        internal static Image BuildArtwork(Transform parent, string name, Vector2 size, Vector2 center) // 원본 그림의 비율을 유지하는 미리보기
        { // 이미지 미리보기 조립 시작
            var frame = UIFactory.Image(name + "Frame", parent, null, new Color32(15, 34, 51, 255)); // 배경 그림 전의 어두운 미리보기 바탕
            UIFactory.Place(frame.rectTransform, size, center); // 실제 미리보기의 잘리는 영역
            frame.gameObject.AddComponent<RectMask2D>(); // 가로 세로 비율이 다른 그림 가장자리 가리기
            var artwork = UIFactory.Image(name, frame.transform, null, Color.white); // 화면에서 실제로 바꿀 전투 배경
            artwork.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // 그림을 늘리지 않고 영역 채우기
            artwork.enabled = false; // 실제 원본과 연결하기 전 그림 숨김
            return artwork; // 런타임에 원본을 지정할 이미지
        } // 이미지 미리보기 조립 끝

        private static void StyleCardButton(UIFactory ui, Button button) // 큰 행성과 스테이지 카드의 배경 설정
        { // 카드 입력 면 조정 시작
            var body = (Image)button.targetGraphic; // 배경 맨 아래의 버튼 클릭 면
            body.sprite = ui.Theme.rounded; // 넓은 카드에 맞는 둥근 스프라이트
            body.type = Image.Type.Sliced; // 카드 크기와 무관한 모서리 표현
            body.color = PanelColor; // 행성과 글자가 선명한 반투명 어두운 면
            button.transform.Find("Border").gameObject.SetActive(true); // 밝은 배경에서 카드의 가는 테두리 복원
        } // 카드 입력 면 조정 끝

        private static TMP_Text TextAt(UIFactory ui, Transform parent, string name, string label, Vector2 center, Vector2 size, float fontSize, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft) // 플레이어에게 필요한 입장 정보 위치 지정
        { // 스테이지 글자 배치 시작
            var text = ui.Text(name, parent, label, fontSize, ui.Theme.textPrimary, FontStyles.Normal, alignment); // 같은 허브 테마와 글자 정렬
            UIFactory.Place(text.rectTransform, size, center); // 보상·편성·상세의 화면 배치
            return text; // 표시 문구를 갱신할 텍스트 참조
        } // 스테이지 글자 배치 끝

        private static Button ButtonAt(UIFactory ui, Transform parent, string name, string label, Vector2 center, Vector2 size, ButtonStyle style = ButtonStyle.Secondary) // 선택과 확인 버튼 배치
        { // 스테이지 버튼 배치 시작
            var button = ui.Button(name, parent, label, style, 22f); // 공통 테마와 한글 버튼 라벨
            UIFactory.Place(button.GetComponent<RectTransform>(), size, center); // 각 조작의 화면 크기와 위치
            return button; // 실제 입력에 연결할 버튼 반환
        } // 스테이지 버튼 배치 끝
    } // 스테이지 화면 조립 끝
} // 스테이지 선택 도구 영역 끝

using ProjectP.Data; // 메인과 패시브 편성 자리 수
using ProjectP.MainHub; // 런타임 편성 화면 연결
using TMPro; // 편성 슬롯과 화면 피드백 문구
using UnityEngine; // UI 크기와 위치
using UnityEngine.UI; // 편성 버튼과 스크롤 목록

namespace ProjectP.EditorTools // 메인 허브 화면 조립
{ // 편성 조립 영역 시작
    internal static class PartyFormationPanelBuilder // 파티 조작과 보유 목록 조립
    { // 편성 화면 조립 시작
        public static void Build(UIFactory ui, RectTransform parent) // 허브 안에 편성 슬롯과 후보 목록 생성
        { // 편성 패널 배치 시작
            var slots = new Button[PartyFormation.SlotCount]; // 메인과 패시브 조작에 사용하는 버튼
            var labels = new TMP_Text[slots.Length]; // 역할과 대표 스킬을 표시할 슬롯 글자
            for (var i = 0; i < slots.Length; i++) // 역할 순서에 따라 왼쪽에 네 자리 배치
            { // 역할별 편성 자리 시작
                var y = 163f - 96f * i; // 메인부터 패시브 순서의 세로 위치
                slots[i] = ButtonAt(ui, parent, $"PartySlot{i + 1:00}", "", new Vector2(-354f, y), new Vector2(520f, 78f)); // 실제 편성 역할 선택
                labels[i] = slots[i].GetComponentInChildren<TMP_Text>(); // 역할과 캐릭터 정보 라벨
                labels[i].name = $"PartySlot{i + 1:00}Name"; // 역할별 화면 요소 이름
                labels[i].alignment = TextAlignmentOptions.MidlineLeft; // 역할과 스킬을 같은 기준에 정렬
            } // 역할별 편성 자리 끝
            var clear = ButtonAt(ui, parent, "PartyClearSlot", "선택 자리 비우기", new Vector2(-476f, -235f), new Vector2(240f, 58f)); // 편성 자리를 비울 실제 버튼
            var confirm = ButtonAt(ui, parent, "PartyConfirm", "편성 확정", new Vector2(-218f, -235f), new Vector2(224f, 58f), ButtonStyle.Primary); // 검증된 편성 저장
            var candidate = BuildCharacterRoster(ui, parent, "PartyRoster", "편성 후보", new Vector2(679f, 390f), new Vector2(253f, 13f)); // 보유 목록의 런타임 후보 템플릿
            var passive = ui.Text("PartyPassive", parent, "", 22f, ui.Theme.textSecondary, FontStyles.Normal, TextAlignmentOptions.MidlineLeft); // 선택 역할의 패시브 효과
            UIFactory.Place(passive.rectTransform, new Vector2(652f, 61f), new Vector2(260f, -225f)); // 목록 아래 효과 안내
            var feedback = ui.Text("PartyFeedback", parent, "", 21f, ui.Theme.accent, FontStyles.Normal, TextAlignmentOptions.MidlineLeft); // 중복·빈자리·저장 피드백
            UIFactory.Place(feedback.rectTransform, new Vector2(652f, 45f), new Vector2(260f, -287f)); // 패시브 아래 편성 상태 문구

            var view = parent.gameObject.AddComponent<PartyFormationPanel>(); // 실제 게임 데이터와 편성 조작 연결
            UIFactory.WireArray(view, "slots", slots); // 사용자 입력용 역할 자리
            UIFactory.WireArray(view, "slotNames", labels); // 캐릭터 이름과 대표 스킬 문구
            UIFactory.Wire(view, ("candidateTemplate", candidate), ("clearSlot", clear), ("confirm", confirm), ("passive", passive), ("feedback", feedback)); // 목록·검증·저장 조작 참조
        } // 편성 패널 배치 끝

        internal static Button BuildCharacterRoster(UIFactory ui, RectTransform parent, string name, string label, Vector2 size, Vector2 position) // 허브의 보유 캐릭터 스크롤 목록 조립
        { // 보유 미리보기 배치 시작
            var roster = ui.Card(name, parent, size, position); // 실제 보유 후보 선택 영역
            var title = ui.Text(name + "Title", roster, label, 26f, ui.Theme.textPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft); // 보유 목록 제목
            UIFactory.Place(title.rectTransform, new Vector2(size.x - 64f, 43f), new Vector2(0f, size.y * 0.5f - 37f)); // 후보 패널 상단
            var viewport = UIFactory.Image("RosterViewport", roster, null, Color.clear, raycast: true).rectTransform; // 휠과 드래그를 받는 투명 후보 영역
            UIFactory.Place(viewport, new Vector2(size.x - 60f, size.y - 66f), new Vector2(0f, -22f)); // 16명의 초기 목록을 한 화면에 배치
            viewport.gameObject.AddComponent<RectMask2D>(); // 화면 밖의 목록 버튼 잘라내기
            var content = UIFactory.Rect("RosterContent", viewport); // 실제 후보 버튼 배치 영역
            content.anchorMin = new Vector2(0f, 1f); // 스크롤 내용의 위쪽 기준점
            content.anchorMax = new Vector2(1f, 1f); // 뷰포트 너비에 맞추는 오른쪽 기준점
            content.pivot = new Vector2(0.5f, 1f); // 목록의 중심 위쪽을 기준으로 높이 확장
            content.anchoredPosition = Vector2.zero; // 첫 줄이 위쪽부터 보이는 배치
            content.sizeDelta = Vector2.zero; // 후보 수에 따라 높이를 계산하는 초기값
            var grid = content.gameObject.AddComponent<GridLayoutGroup>(); // 후보 선택 버튼의 고정 열 레이아웃
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; // 정해진 열 수 사용
            grid.constraintCount = 4; // 초기 캐릭터 16명의 네 열 배치
            grid.cellSize = new Vector2((size.x - 135f) / 4f, 62f); // 같은 4열 안에서 후보 버튼의 너비
            grid.spacing = new Vector2(13f, 14f); // 후보 버튼 사이 간격
            grid.childAlignment = TextAnchor.UpperCenter; // 목록 너비의 가운데에서 위부터 배치
            var fit = content.gameObject.AddComponent<ContentSizeFitter>(); // 추가 해금 캐릭터만큼 스크롤 영역 확장
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize; // 실제 목록에 맞춰 높이 계산
            var scroll = viewport.gameObject.AddComponent<ScrollRect>(); // 마우스 휠과 드래그 목록
            scroll.viewport = viewport; // 화면에 보이는 후보 범위
            scroll.content = content; // 스크롤되는 캐릭터 카드 모음
            scroll.horizontal = false; // 후보 목록의 가로 이동 제한
            scroll.movementType = ScrollRect.MovementType.Clamped; // 목록 끝에서 범위 유지
            scroll.scrollSensitivity = 30f; // 휠 한 단계 이동 거리
            var template = ui.Button(name + "ChoiceTemplate", content, "", ButtonStyle.Secondary, 22f); // 실제 보유 목록으로 복사할 후보 버튼
            template.gameObject.SetActive(false); // 빈 템플릿 자리 감춤
            return template; // 런타임에서 사용하는 후보 공통 부품
        } // 보유 미리보기 배치 끝

        private static Button ButtonAt(UIFactory ui, Transform parent, string name, string label, Vector2 center, Vector2 size, ButtonStyle style = ButtonStyle.Secondary) // 편성 화면용 버튼 배치
        { // 편성 버튼 조립 시작
            var button = ui.Button(name, parent, label, style, 22f); // 공통 버튼 테마와 역할 글자
            UIFactory.Place(button.GetComponent<RectTransform>(), size, center); // 화면 위치와 입력 범위
            return button; // 런타임 입력에서 사용하는 버튼
        } // 편성 버튼 조립 끝
    } // 편성 화면 조립 끝
} // 편성 조립 영역 끝

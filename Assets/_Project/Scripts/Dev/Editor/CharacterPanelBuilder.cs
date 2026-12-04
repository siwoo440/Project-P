using ProjectP.MainHub; // 정식 캐릭터 상세 화면 연결
using TMPro; // 캐릭터 정보 글자 배치
using UnityEngine; // UI 위치와 크기
using UnityEngine.UI; // 실제 메뉴 선택 버튼

namespace ProjectP.EditorTools // 메인 허브 조립 도구
{ // 캐릭터 화면 조립 영역 시작
    internal static class CharacterPanelBuilder // 캐릭터 목록과 상세 조립
    { // 화면 조립 시작
        public static void Build(UIFactory ui, RectTransform parent) // MainHub 내부에 캐릭터 화면 추가
        { // 목록과 상세 생성 시작
            var roster = ui.Card("CharacterRoster", parent, new Vector2(425f, 488f), new Vector2(-424f, -37f)); // 왼쪽 캐릭터 목록 영역
            PlaceText(ui, roster, "RosterTitle", "보유 캐릭터", new Vector2(0f, 185f), new Vector2(365f, 43f), 25f, FontStyles.Bold); // 목록 머리말
            var slots = new Button[CharacterPanel.PageSize]; // 목록 한 화면의 캐릭터 자리
            for (var i = 0; i < slots.Length; i++) // 읽기 순서대로 버튼 자리 배치
            { // 목록 자리 조립 시작
                var center = new Vector2(-147f + 98f * (i % 4), 118f - 82f * (i / 4)); // 4열 캐릭터 버튼 위치
                slots[i] = PlaceButton(ui, roster, $"CharacterSlot{i + 1:00}", "", center, new Vector2(86f, 62f)); // 실제 보유 정보로 채울 선택 버튼
            } // 목록 자리 조립 끝
            var previousPage = PlaceButton(ui, roster, "CharacterPrevPage", "이전 목록", new Vector2(-81f, -196f), new Vector2(140f, 44f)); // 목록 이전 페이지
            var nextPage = PlaceButton(ui, roster, "CharacterNextPage", "다음 목록", new Vector2(81f, -196f), new Vector2(140f, 44f)); // 목록 다음 페이지

            var detail = ui.Card("CharacterDetails", parent, new Vector2(825f, 502f), new Vector2(212f, -37f)); // 오른쪽 캐릭터 상세 영역
            var preview = UIFactory.Image("CharacterPreview", detail, null, Color.white); // 등록된 유형별 보석 프리뷰
            preview.preserveAspect = true; // 유형별 원본 그림 비율 유지
            UIFactory.Place(preview.rectTransform, new Vector2(144f, 144f), new Vector2(-294f, 127f)); // 상세 왼쪽 위 프리뷰
            var name = PlaceText(ui, detail, "CharacterName", "", new Vector2(67f, 178f), new Vector2(610f, 48f), 30f, FontStyles.Bold); // 선택한 캐릭터 이름
            var growth = PlaceText(ui, detail, "CharacterGrowth", "", new Vector2(67f, 128f), new Vector2(610f, 42f), 23f); // 캐릭터 레벨과 경험치
            var stats = PlaceText(ui, detail, "CharacterStats", "", new Vector2(-180f, -84f), new Vector2(385f, 259f), 24f); // 기본·현재·레벨당 능력치 5종
            stats.alignment = TextAlignmentOptions.TopLeft; // 통계 첫 줄에서 아래로 읽는 배치

            var skills = ui.Card("CharacterSkillCard", detail, new Vector2(344f, 225f), new Vector2(211f, -31f), ui.Theme.surfaceRaised); // 대표 스킬 조작과 효과 카드
            PlaceText(ui, skills, "SkillTitle", "보유 스킬", new Vector2(0f, 84f), new Vector2(298f, 39f), 23f, FontStyles.Bold); // 스킬 카드 제목
            var skill = PlaceText(ui, skills, "CharacterSkill", "", new Vector2(0f, 32f), new Vector2(298f, 62f), 20f); // 스킬 ID·레벨·효과·쿨타임 표시
            var previousSkill = PlaceButton(ui, skills, "CharacterPrevSkill", "‹", new Vector2(-121f, -41f), new Vector2(47f, 50f)); // 앞쪽 보유 스킬로 이동
            var nextSkill = PlaceButton(ui, skills, "CharacterNextSkill", "›", new Vector2(121f, -41f), new Vector2(47f, 50f)); // 다음 보유 스킬로 이동
            var saveSkill = PlaceButton(ui, skills, "CharacterSetSkill", "대표로 지정", new Vector2(0f, -41f), new Vector2(180f, 50f), ButtonStyle.Primary); // 선택한 스킬 사용 확정
            var feedback = PlaceText(ui, skills, "CharacterSkillFeedback", "", new Vector2(0f, -86f), new Vector2(299f, 29f), 17f); // 대표 스킬 저장 상태
            var passive = PlaceText(ui, detail, "CharacterPassive", "", new Vector2(211f, -194f), new Vector2(343f, 80f), 20f); // 패시브 효과와 발동 조건

            var view = parent.gameObject.AddComponent<CharacterPanel>(); // 허브 패널과 캐릭터 UI 로직 연결
            UIFactory.WireArray(view, "slots", slots); // 목록 버튼 배열 직렬화
            UIFactory.Wire(view, ("previousPage", previousPage), ("nextPage", nextPage), ("detail", detail.gameObject), // 목록 이동과 상세 영역
                ("preview", preview), ("characterName", name), ("growth", growth), ("stats", stats), ("passive", passive), // 상세 표시 대상
                ("skillInfo", skill), ("feedback", feedback), ("previousSkill", previousSkill), ("nextSkill", nextSkill), ("setSkill", saveSkill)); // 스킬 선택과 저장 조작
        } // 목록과 상세 생성 끝

        private static TMP_Text PlaceText(UIFactory ui, Transform parent, string name, string label, Vector2 center, Vector2 size, float fontSize, FontStyles style = FontStyles.Normal) // 상세 화면용 왼쪽 정렬 글자
        { // 상세 글자 배치 시작
            var text = ui.Text(name, parent, label, fontSize, ui.Theme.textPrimary, style, TextAlignmentOptions.MidlineLeft); // 공통 테마와 한글 글자 적용
            UIFactory.Place(text.rectTransform, size, center); // 각 정보의 위치와 너비 지정
            return text; // 런타임 표시용 글자 반환
        } // 상세 글자 배치 끝

        private static Button PlaceButton(UIFactory ui, Transform parent, string name, string label, Vector2 center, Vector2 size, ButtonStyle style = ButtonStyle.Secondary) // 목록과 스킬의 공통 버튼 배치
        { // 캐릭터 화면 버튼 생성 시작
            var button = ui.Button(name, parent, label, style, 20f); // 공통 버튼 스타일과 글자 크기
            UIFactory.Place(button.GetComponent<RectTransform>(), size, center); // 버튼의 개별 크기와 위치
            return button; // 실제 조작에 연결할 버튼 반환
        } // 캐릭터 화면 버튼 생성 끝
    } // 화면 조립 끝
} // 캐릭터 화면 조립 영역 끝

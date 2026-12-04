using ProjectP.MainHub; // 성장 패널의 실제 런타임 조작
using TMPro; // 캐릭터 레벨과 비용 문구
using UnityEngine; // 허브 안 성장 화면 위치
using UnityEngine.UI; // 대표 스킬 강화 버튼

namespace ProjectP.EditorTools // MainHub 성장 화면 조립
{ // 성장 조립 영역 시작
    internal static class GrowthPanelBuilder // 보유 목록·능력치·스킬 강화 연결
    { // 성장 패널 조립 시작
        public static GrowthPanel Build(UIFactory ui, RectTransform parent) // 같은 허브의 성장 화면 구성
        { // 목록과 성장 정보 배치 시작
            var template = PartyFormationPanelBuilder.BuildCharacterRoster(ui, parent, "GrowthCharacterRoster", "보유 캐릭터", new Vector2(609f, 407f), new Vector2(-337f, -40f)); // 편성과 같은 실제 후보 목록
            var card = ui.Card("GrowthDetails", parent, new Vector2(646f, 407f), new Vector2(306f, -40f)); // 최신 성장과 스킬 강화 영역
            var identity = TextAt(ui, card, "GrowthIdentity", new Vector2(0f, 146f), new Vector2(555f, 44f), 26f); // 선택한 현재 레벨과 경험치
            var stats = TextAt(ui, card, "GrowthStats", new Vector2(-147f, -7f), new Vector2(270f, 203f), 20f); // 기본과 현재, 레벨당 능력치
            stats.alignment = TextAlignmentOptions.TopLeft; // 다섯 능력치를 위에서부터 정렬
            var skill = TextAt(ui, card, "GrowthSkill", new Vector2(142f, 56f), new Vector2(267f, 73f), 21f); // 대표 스킬 이름과 강화 레벨
            var cost = TextAt(ui, card, "GrowthCost", new Vector2(142f, -14f), new Vector2(267f, 42f), 18f); // 다음 단계 공유 재화 비용
            var enhance = ui.Button("GrowthEnhance", card, "대표 스킬 강화", ButtonStyle.Primary, 22f); // 영구 강화 구매 요청
            UIFactory.Place(enhance.GetComponent<RectTransform>(), new Vector2(248f, 56f), new Vector2(142f, -77f)); // 성장 비용 아래 확정 버튼
            var feedback = TextAt(ui, card, "GrowthFeedback", new Vector2(0f, -152f), new Vector2(555f, 49f), 20f); // 저장 상태 또는 성공 결과

            var panel = parent.gameObject.AddComponent<GrowthPanel>(); // 성장 데이터와 화면 상호작용 연결
            UIFactory.Wire(panel, ("characterTemplate", template), ("identity", identity), ("stats", stats), ("skill", skill), // 캐릭터 선택과 성장 표시
                ("cost", cost), ("feedback", feedback), ("enhance", enhance)); // 비용·저장·강화 요청 연결
            return panel; // 공용 재화의 즉시 갱신 참조
        } // 목록과 성장 정보 배치 끝

        private static TMP_Text TextAt(UIFactory ui, Transform parent, string name, Vector2 position, Vector2 size, float fontSize) // 영구 성장 정보의 공통 글자 배치
        { // 성장 글자 생성 시작
            var text = ui.Text(name, parent, "", fontSize, ui.Theme.textPrimary, FontStyles.Normal, TextAlignmentOptions.MidlineLeft); // 허브 글꼴과 왼쪽 정렬
            UIFactory.Place(text.rectTransform, size, position); // 성장 글자의 화면 위치
            return text; // 실제 게임 값과 연결할 글자 참조
        } // 성장 글자 생성 끝
    } // 성장 패널 조립 끝
} // 성장 조립 영역 끝

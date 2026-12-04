using ProjectP.MainHub; // 정식 스테이지 선택 동작
using TMPro; // 챕터·보상·편성 확인 문구
using UnityEngine; // 버튼과 글자의 화면 위치
using UnityEngine.UI; // 실제 스테이지 선택 버튼과 목록 배치

namespace ProjectP.EditorTools // MainHub의 스테이지 선택 화면 조립
{ // 스테이지 선택 도구 영역 시작
    internal static class StageSelectPanelBuilder // 스테이지 목록과 입장 확인 UI 조립
    { // 스테이지 화면 조립 시작
        public static StageSelectPanel Build(UIFactory ui, RectTransform parent) // 같은 허브 씬에 선택과 편성 확인 배치
        { // 스테이지 선택 UI 구성 시작
            var catalog = ui.Card("StageCatalog", parent, new Vector2(449f, 481f), new Vector2(-405f, -31f)); // 왼쪽 챕터와 스테이지 목록
            var chapter = TextAt(ui, catalog, "StageChapter", "", new Vector2(0f, 179f), new Vector2(245f, 54f), 28f, TextAlignmentOptions.Center); // 현재 카탈로그 챕터
            var previous = ButtonAt(ui, catalog, "StagePrevChapter", "이전", new Vector2(-167f, 179f), new Vector2(73f, 48f)); // 이전 챕터로 이동
            var next = ButtonAt(ui, catalog, "StageNextChapter", "다음", new Vector2(167f, 179f), new Vector2(73f, 48f)); // 다음 챕터로 이동
            var list = UIFactory.Rect("StageChoiceList", catalog); // 챕터 내 스테이지 목록 자리
            UIFactory.Place(list, new Vector2(403f, 340f), new Vector2(0f, -44f)); // 다섯 스테이지를 나열할 본문
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>(); // 스테이지 오름차순 세로 배치
            layout.spacing = 10f; // 선택지 사이 여백
            layout.childAlignment = TextAnchor.UpperCenter; // 선택지의 좌우 가운데 정렬
            layout.childControlHeight = false; // 스테이지 버튼의 읽기 높이 유지
            layout.childControlWidth = false; // 스테이지 버튼의 읽기 너비 유지
            layout.childForceExpandHeight = false; // 작은 목록의 선택지 높이 유지
            layout.childForceExpandWidth = false; // 목록 안 고정 버튼 너비
            var template = ButtonAt(ui, list, "StageChoiceTemplate", "", Vector2.zero, new Vector2(395f, 53f)); // 등록된 스테이지마다 복제할 버튼
            template.gameObject.SetActive(false); // 데이터가 없는 템플릿 감춤

            var detail = ui.Card("StageInformation", parent, new Vector2(770f, 481f), new Vector2(221f, -31f)); // 오른쪽 스테이지 정보와 확인
            var stage = TextAt(ui, detail, "StageDetails", "스테이지를 선택하세요.", new Vector2(0f, 153f), new Vector2(650f, 86f), 27f); // 스테이지 ID와 권장 정보
            var reward = TextAt(ui, detail, "StageRewardDetails", "", new Vector2(0f, 52f), new Vector2(650f, 86f), 23f); // 실제 클리어 보상과 최초 보상
            var review = ButtonAt(ui, detail, "StageReview", "입장 전 편성 확인", new Vector2(0f, -48f), new Vector2(355f, 55f), ButtonStyle.Primary); // 선택 스테이지의 편성 확인 열기
            var confirmation = ui.Card("StageConfirmPanel", detail, new Vector2(653f, 176f), new Vector2(0f, -105f), ui.Theme.surfaceRaised); // 최종 입장 확인 영역
            var party = TextAt(ui, confirmation, "StagePartyReview", "", new Vector2(0f, 39f), new Vector2(570f, 77f), 22f); // 현재 확정 파티의 실제 역할
            var cancel = ButtonAt(ui, confirmation, "StageCancelReview", "돌아가기", new Vector2(-148f, -43f), new Vector2(248f, 52f)); // 상세 보기로 돌아가기
            var enter = ButtonAt(ui, confirmation, "StageEnter", "스테이지 입장", new Vector2(148f, -43f), new Vector2(248f, 52f), ButtonStyle.Primary); // 새 스테이지 세션 확정
            confirmation.gameObject.SetActive(false); // 스테이지를 고르고 편성 확인 전에는 숨김
            var feedback = TextAt(ui, detail, "StageSelectFeedback", "", new Vector2(0f, -214f), new Vector2(650f, 38f), 20f); // 스테이지 잠금과 진입 상태

            var view = parent.gameObject.AddComponent<StageSelectPanel>(); // 실제 메인 허브 탐색과 스테이지 시작 연결
            UIFactory.Wire(view, ("chapterTitle", chapter), ("previousChapter", previous), ("nextChapter", next), ("stageTemplate", template), // 카탈로그와 챕터 이동
                ("stageDetails", stage), ("rewardDetails", reward), ("review", review), ("reviewPanel", confirmation.gameObject), // 상세 정보와 편성 확인
                ("partyReview", party), ("cancel", cancel), ("enter", enter), ("feedback", feedback)); // 편성 확인에서 입장하는 조작
            return view; // 허브의 공통 입장 흐름을 연결할 패널
        } // 스테이지 선택 UI 구성 끝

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

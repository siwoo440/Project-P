using ProjectP.MainHub; // 실제 허브의 입장과 설정 동작
using TMPro; // 허브 이름과 스테이지 안내
using UnityEditor; // 에디터 조립 메뉴
using UnityEngine; // Unity 화면 위치와 색
using UnityEngine.UI; // 스테이지 진입과 타이틀 버튼

namespace ProjectP.EditorTools // 정식 MainHub 화면 조립
{ // MainHub 조립 영역 시작
    internal static class MainHubUIBuilder // 정식 씬의 첫 플레이 진입 UI 조립
    { // 허브 조립 시작
        private const string ScenePath = "Assets/_Project/Scenes/02_MainHub.unity"; // 기존 정식 허브 씬 경로
        private const string RootName = "[MainHubUI]"; // 재조립에서 교체할 허브 화면 루트

        [MenuItem("Project P/Rebuild/02_MainHub UI")] // 에디터의 독립 허브 조립 메뉴
        public static void Rebuild() => Build(UIFactory.Load()); // 배치와 수동 조립의 공통 진입점

        public static void Build(UIFactory ui) // 02_MainHub에 대표 스테이지 진입 연결
        { // 허브 씬 조립 시작
            var scene = UIFactory.OpenScene(ScenePath); // 기존 씬의 카메라와 조명을 유지
            UIFactory.RemoveRoots(scene, RootName); // 이전에 조립한 싱글 UI 교체
            UIFactory.CreateEventSystem(); // 실제 버튼 조작 입력 연결
            var root = ui.Canvas(RootName); // 기존 공통 해상도 적용
            ui.Background(root.transform); // 정식 프로젝트 배경 적용
            var panel = ui.Card("StageEntryPanel", root.transform, new Vector2(900f, 485f), Vector2.zero); // 첫 플레이 입장 영역
            var title = ui.Text("StageEntryTitle", panel, "첫 스테이지", 58f, ui.Theme.textPrimary, FontStyles.Bold); // 사용자에게 제공되는 입장 대상
            UIFactory.Place(title.rectTransform, new Vector2(780f, 82f), new Vector2(0f, 143f)); // 시선 중앙의 스테이지 제목
            var party = ui.Text("PrototypeParty", panel, "대표 파티   CH001 · CH005 · CH009 · CH013", 26f, ui.Theme.textSecondary); // 함께 들어갈 네 캐릭터 확인
            UIFactory.Place(party.rectTransform, new Vector2(780f, 56f), new Vector2(0f, 62f)); // 제목 아래 실제 대표 편성
            var entry = ButtonAt(ui, panel, "PrototypeStageStart", "프로토타입 입장", new Vector2(0f, -43f), 365f, ButtonStyle.Primary); // 스테이지 입장 버튼
            var status = ui.Text("StageEntryStatus", panel, "", 24f, ui.Theme.textSecondary); // 입장할 수 없을 때의 실제 오류 안내
            UIFactory.Place(status.rectTransform, new Vector2(790f, 80f), new Vector2(0f, -163f)); // 입장 버튼 아래 준비 상태 표시

            var titleReturn = ButtonAt(ui, root.transform, "HubReturnTitle", "타이틀", new Vector2(-743f, 431f), 165f, ButtonStyle.Secondary); // 기본 메뉴로 돌아가는 조작
            var options = ButtonAt(ui, root.transform, "HubSettingsButton", "설정", new Vector2(743f, 431f), 165f, ButtonStyle.Secondary); // 허브 설정 열기
            var settings = TitleUIBuilder.BuildSettingsPanel(ui, root.transform); // 기존 공통 볼륨 창 재사용
            var screen = root.AddComponent<MainHubScreen>(); // 버튼과 실제 스테이지 진입 동작 연결
            UIFactory.Wire(screen, ("startPrototype", entry), ("returnTitle", titleReturn), ("settingsButton", options), ("settings", settings), ("status", status)); // 허브 컴포넌트에 실제 참조 기록
            UIFactory.SetLayerRecursively(root, LayerMask.NameToLayer("UI")); // 버튼과 설정 전체 UI 레이어와 동일하게 적용
            UIFactory.SaveScene(scene); // 빌드에서 사용할 허브 씬 저장
            Debug.Log("[MainHubUIBuilder] 02_MainHub 화면 조립 완료"); // 배치 실행 완료 결과 출력
        } // 허브 씬 조립 끝

        private static Button ButtonAt(UIFactory ui, Transform parent, string name, string label, Vector2 position, float width, ButtonStyle style) // 같은 허브 테마를 쓰는 버튼 배치
        { // 허브 버튼 생성 시작
            var button = ui.Button(name, parent, label, style, 27f); // 기존 버튼 스타일과 한글 글자 적용
            UIFactory.Place(button.GetComponent<RectTransform>(), new Vector2(width, 62f), position); // 버튼마다 지정한 위치와 크기
            return button; // 실제 허브 동작에 사용할 버튼
        } // 허브 버튼 생성 끝
    } // 허브 조립 끝
} // MainHub 조립 영역 끝

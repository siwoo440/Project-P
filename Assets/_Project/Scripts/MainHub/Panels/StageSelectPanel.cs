using System; // 장 선택 범위와 초기 목록
using System.Collections.Generic; // 등록한 스테이지 버튼 재사용
using System.Linq; // 챕터 분류와 편성 정보 표시
using ProjectP.Core; // 진행 저장과 카탈로그 조회
using ProjectP.Data; // 스테이지와 보상 정의
using ProjectP.Gameplay.Stage; // 입장 규칙과 실제 정산용 보상
using TMPro; // 스테이지·보상·파티 확인 문구
using UnityEngine; // 허브 패널 컴포넌트
using UnityEngine.UI; // 챕터·스테이지 선택 버튼

namespace ProjectP.MainHub // 메인 허브의 스테이지 선택 화면
{ // 스테이지 화면 영역 시작
    public sealed class StageSelectPanel : MonoBehaviour // 등록된 스테이지와 입장 확인 화면
    { // 스테이지 패널 시작
        [SerializeField] private MainHubScreen hub; // 정식 Gameplay 씬 전환에 사용하는 허브
        [SerializeField] private GameObject planetGateway; // 행성과 기존 캠페인을 고르는 첫 화면
        [SerializeField] private GameObject gatewayBackdrop; // 행성 항로의 전용 성운 배경
        [SerializeField] private Button[] planetChoices; // 항로를 따라 고정된 순서의 행성 버튼
        [SerializeField] private Button campaign; // 기존 챕터의 스테이지 열기
        [SerializeField] private GameObject stageBrowser; // 선택한 행성 또는 챕터의 스테이지 화면
        [SerializeField] private Button planetBack; // 행성 선택 화면으로 복귀
        [SerializeField] private TMP_Text chapterTitle; // 표시 중인 챕터 번호
        [SerializeField] private Button previousChapter; // 앞 챕터 목록
        [SerializeField] private Button nextChapter; // 다음 챕터 목록
        [SerializeField] private Button stageTemplate; // 스테이지 목록의 버튼 원본
        [SerializeField] private ScrollRect stageScroll; // 열 개 스테이지를 탐색할 목록
        [SerializeField] private Image stageArtwork; // 선택한 스테이지 전투 배경 미리보기
        [SerializeField] private TMP_Text stageDetails; // 권장 레벨과 전체 방 수
        [SerializeField] private TMP_Text rewardDetails; // 정산에 사용하는 실제 스테이지 보상
        [SerializeField] private Button review; // 선택한 스테이지의 편성 확인
        [SerializeField] private GameObject reviewPanel; // 입장 전 편성 확인 영역
        [SerializeField] private TMP_Text confirmStage; // 편성 확인 창의 선택 스테이지 정보
        [SerializeField] private TMP_Text confirmFeedback; // 편성 확인 창의 진입 결과
        [SerializeField] private TMP_Text partyReview; // 저장한 메인과 패시브 목록
        [SerializeField] private TMP_Text feedback; // 잠금·편성 오류·전환 결과
        [SerializeField] private Button cancel; // 편성 확인에서 스테이지 상세로 복귀
        [SerializeField] private Button enter; // 확정한 스테이지의 새 도전 시작

        private readonly List<Button> stageButtons = new List<Button>(); // 챕터 목록에 재사용할 스테이지 버튼
        private IGrouping<int, StageData>[] chapters = Array.Empty<IGrouping<int, StageData>>(); // 챕터별 스테이지 원본 묶음
        private IReadOnlyList<StageData> visibleStages = Array.Empty<StageData>(); // 선택한 행성 또는 챕터의 스테이지
        private PlanetData selectedPlanet; // 현재 열린 행성 원본
        private StageData selected; // 입장을 검토하는 스테이지
        private int chapterIndex; // 표시 중인 챕터 위치
        private bool reviewing; // 최종 입장 전 편성 확인 여부
        internal bool IsPlanetGateway => planetGateway != null && planetGateway.activeInHierarchy; // 행성 지도인지 스테이지 목록인지 구분
        internal RectTransform FirstPlayContext => IsPlanetGateway || selected == null ? null : reviewing ? partyReview.rectTransform : stageDetails.rectTransform; // 스테이지 상세나 확인할 최종 편성 정보

        internal Button FirstPlayTarget // 현재 화면에서 실제로 누를 수 있는 추천 버튼
        { // 안내 대상 찾기 시작
            get // 행성·목록·편성 확인 화면의 다음 조작 조회
            { // 현재 목록 위치 확인 시작
                if (IsPlanetGateway) return planetChoices.FirstOrDefault(button => button.isActiveAndEnabled && button.interactable) ?? campaign; // 신록부터 표시하는 기존 행성 배열
                if (reviewing) return enter.interactable ? enter : cancel; // 실제 편성 조건에 따른 입장 또는 복귀 버튼
                if (selected != null && review.interactable) return review; // 선택한 스테이지의 편성 확인 버튼
                var save = GameServices.Save.Data; // 실제 도전 가능 여부를 판단할 진행 기록
                for (var index = 0; index < visibleStages.Count; index++) // 각 목록 행의 실제 스테이지 조회
                { // 첫 입장 대상 탐색 시작
                    var button = stageButtons[index]; // 이 스테이지와 연결된 화면 버튼
                    if (button.isActiveAndEnabled && button.interactable && StageEntry.IsUnlocked(visibleStages[index], save)) return button; // 실제 입장 가능한 첫 버튼 선택
                } // 첫 입장 대상 탐색 끝
                return null; // 열린 스테이지가 없는 목록의 손 시범 생략
            } // 현재 목록 위치 확인 끝
        } // 안내 대상 찾기 끝

        private void Awake() // 목록·확인·입장 버튼에 조작 연결
        { // 스테이지 조작 초기화 시작
            previousChapter.onClick.AddListener(() => BrowseChapter(-1)); // 이전 챕터
            nextChapter.onClick.AddListener(() => BrowseChapter(1)); // 다음 챕터
            review.onClick.AddListener(BeginReview); // 선택한 스테이지의 확정 파티 확인
            cancel.onClick.AddListener(CancelReview); // 스테이지 상세로 돌아가기
            enter.onClick.AddListener(Enter); // 선택 결과를 확정하여 Gameplay 시작
            if (planetGateway == null) return; // 이전에 조립된 챕터 화면 지원
            campaign.onClick.AddListener(OpenCampaign); // 기존 챕터 선택 목록 열기
            planetBack.onClick.AddListener(ShowGateway); // 스테이지 목록에서 행성 선택 복귀
            for (var i = 0; i < planetChoices.Length; i++) // 등록 순서와 같은 카드에 클릭 연결
            { // 행성 클릭 등록 시작
                var index = i; // 행성 카드의 고정 순번
                planetChoices[i].onClick.AddListener(() => OpenPlanet(index)); // 이 카드가 가리키는 행성 선택
            } // 행성 클릭 등록 끝
        } // 스테이지 조작 초기화 끝

        private void OnEnable() // 허브 진입 시 실제 카탈로그와 진행으로 갱신
        { // 챕터와 스테이지 표시 시작
            var previous = chapters.Length > 0 ? chapters[chapterIndex].Key : Math.Max(1, GameServices.Save.Data.currentChapter); // 현재 진행 또는 앞서 열었던 챕터
            chapters = GameServices.Data.Database.Stages.Where(stage => stage != null && stage.ChapterNumber > 0) // 실제로 정리된 챕터의 등록 스테이지
                .OrderBy(stage => stage.ChapterNumber).ThenBy(stage => stage.StageIndexInChapter).GroupBy(stage => stage.ChapterNumber).ToArray(); // 챕터와 스테이지 순번 기준 분류
            chapterIndex = Math.Max(0, Array.FindIndex(chapters, chapter => chapter.Key == previous)); // 현재 표시할 챕터 위치
            ShowGateway(); // 행성 또는 기존 챕터를 선택하는 화면 표시
        } // 챕터와 스테이지 표시 끝

        private void OnDisable() // 허브의 다른 패널로 이동하면 행성 배경 닫기
        { // 행성 배경 해제 시작
            if (gatewayBackdrop != null) gatewayBackdrop.SetActive(false); // 우주선이나 다음 씬의 기본 배경 표시
        } // 행성 배경 해제 끝

        public void ReviewStage(string stageId) // 기존 바로 가기에서 공통 입장 확인 사용
        { // 지정 스테이지 선택 시작
            var database = GameServices.Data.Database; // 행성과 기존 캠페인의 공통 검색
            var stage = database.GetStage(stageId); // 지정한 스테이지의 실제 원본
            if (stage == null) return; // 등록되지 않은 스테이지의 바로 가기 제외
            if (stage.IsPlanetStage) // 행성 스테이지의 바로 가기
            { // 소속 행성 선택 시작
                selectedPlanet = database.Planets.FirstOrDefault(planet => planet != null && planet.Id == stage.PlanetId); // 실제 소속 행성 조회
                if (selectedPlanet == null) return; // 소속이 없는 스테이지의 바로 가기 제외
            } // 소속 행성 선택 끝
            else // 기존 캠페인 스테이지의 바로 가기
            { // 기존 챕터 선택 시작
                var index = Array.FindIndex(chapters, chapter => chapter.Key == stage.ChapterNumber); // 스테이지의 소속 챕터 순번
                if (index < 0) return; // 등록되지 않은 챕터의 바로 가기 제외
                chapterIndex = index; // 지정한 챕터 선택
                selectedPlanet = null; // 캠페인 스테이지 목록 표시
            } // 기존 챕터 선택 끝
            selected = stage; // 같은 상세 UI에 지정한 원본 표시
            reviewing = StageEntry.IsUnlocked(selected, GameServices.Save.Data); // 잠금 규칙을 적용한 파티 확인
            OpenBrowser(); // 해당 목록과 편성 확인 표시
            if (reviewing) cancel.Select(); // 바로 가기 확인 창 안에서 키보드 탐색 시작
        } // 지정 스테이지 선택 끝

        private void ShowGateway() // 행성 카드와 기존 캠페인 진입 버튼 갱신
        { // 행성 선택 표시 시작
            if (planetGateway == null) // 이전 챕터 화면의 기존 진입 방식
            { // 이전 씬 호환 시작
                OpenCampaign(); // 기존 카탈로그 바로 열기
                return; // 행성 카드 참조가 없는 씬의 목록 처리 완료
            } // 이전 씬 호환 끝
            var planets = GameServices.Data.Database.Planets; // 실제 출시 순서의 행성 카탈로그
            var cleared = GameServices.Save.Data.clearedStageIds; // 저장된 행성별 완료 진행
            for (var i = 0; i < planetChoices.Length; i++) // 조립된 행성 카드와 카탈로그 연결
            { // 행성 카드 표시 시작
                var planet = i < planets.Count ? planets[i] : null; // 해당 카드의 실제 행성 원본
                var button = planetChoices[i]; // 등록 순서에 대응하는 클릭 영역
                button.gameObject.SetActive(planet != null); // 미등록 행성 카드 숨김
                if (planet == null) continue; // 없는 행성의 글자와 이미지 설정 생략
                button.transform.Find("Label").GetComponent<TMP_Text>().text = planet.DisplayName; // 행성의 정식 이름
                button.transform.Find("Theme").GetComponent<TMP_Text>().text = planet.Theme; // 지역을 구분하는 환경 정보
                button.transform.Find("Progress").GetComponent<TMP_Text>().text = $"{planet.Stages.Count(stage => cleared?.Contains(stage.Id) == true)} / {planet.Stages.Count} 클리어"; // 실제 행성별 스테이지 완료 수
                SetArtwork(button.transform.Find("Portrait").GetComponent<Image>(), planet.Portrait); // 행성 고유 그림 표시
            } // 행성 카드 표시 끝
            reviewPanel.SetActive(false); // 행성 선택에서 이전 입장 확인 닫기
            stageBrowser.SetActive(false); // 아직 선택하지 않은 스테이지 목록 숨김
            planetGateway.SetActive(true); // 행성 카드와 기존 캠페인 버튼 표시
            if (gatewayBackdrop != null) gatewayBackdrop.SetActive(true); // 행성 항로에서 우주 배경 표시
        } // 행성 선택 표시 끝

        private void OpenPlanet(int index) // 클릭한 카드의 실제 스테이지 카탈로그 표시
        { // 행성 선택 반영 시작
            var planets = GameServices.Data.Database.Planets; // 행성 탐색 원본
            if (index < 0 || index >= planets.Count || planets[index] == null) return; // 미등록 행성 카드 입력 제외
            selectedPlanet = planets[index]; // 선택한 행성의 스테이지 목록 기준
            selected = null; // 새 행성에서 선택할 스테이지 초기화
            reviewing = false; // 다른 행성의 이전 확인 닫기
            OpenBrowser(); // 행성에 등록된 실제 스테이지 표시
            FirstPlayProgress.Record(FirstPlayStep.Planet); // 실제 행성 선택이 완료된 뒤 기록
        } // 행성 선택 반영 끝

        private void OpenCampaign() // 기존 챕터와 진행을 유지한 선택 목록 열기
        { // 기존 캠페인 표시 시작
            selectedPlanet = null; // 행성 대신 진행 중인 챕터 사용
            selected = null; // 기존 스테이지의 선택 해제
            reviewing = false; // 이전 확인 단계 초기화
            OpenBrowser(); // 기존 챕터 카탈로그 표시
            FirstPlayProgress.Record(FirstPlayStep.Planet); // 캠페인 선택도 같은 출발 단계로 기록
        } // 기존 캠페인 표시 끝

        private void OpenBrowser() // 행성 또는 캠페인의 공통 스테이지 목록 열기
        { // 스테이지 목록 화면 표시 시작
            if (planetGateway != null) // 행성 선택을 연결한 현재 허브 씬
            { // 두 목록 화면 전환 시작
                planetGateway.SetActive(false); // 스테이지 선택 중 행성 카드 숨김
                if (gatewayBackdrop != null) gatewayBackdrop.SetActive(false); // 스테이지 목록에서 우주선 배경 복원
                stageBrowser.SetActive(true); // 선택한 지역의 목록과 상세 표시
            } // 두 목록 화면 전환 끝
            RefreshChapter(); // 선택한 지역의 목록 갱신
        } // 스테이지 목록 화면 표시 끝

        private void BrowseChapter(int direction) // 앞뒤 챕터 전환
        { // 챕터 선택 이동 시작
            var index = chapterIndex + direction; // 새로 표시할 챕터 위치
            if (selectedPlanet != null || index < 0 || index >= chapters.Length) return; // 캠페인의 등록 챕터만 이동
            chapterIndex = index; // 해당 챕터 열기
            selected = null; // 이전 챕터의 스테이지 해제
            reviewing = false; // 새 선택을 위한 확인 단계 초기화
            RefreshChapter(); // 새 챕터 목록 표시
        } // 챕터 선택 이동 끝

        private void RefreshChapter() // 현재 챕터의 스테이지 배열과 버튼 구성
        { // 챕터 목록 갱신 시작
            visibleStages = selectedPlanet != null ? selectedPlanet.Stages : chapters.Length > 0 ? chapters[chapterIndex].ToArray() : Array.Empty<StageData>(); // 실제 행성 또는 챕터에 등록된 스테이지
            chapterTitle.text = selectedPlanet != null ? $"{selectedPlanet.DisplayName} · {visibleStages.Count}개 스테이지" : chapters.Length > 0 ? $"챕터 {chapters[chapterIndex].Key}" : "등록된 챕터 없음"; // 표시 중인 지역과 스테이지 정보
            previousChapter.gameObject.SetActive(selectedPlanet == null); // 행성 목록에 챕터 이동 숨김
            nextChapter.gameObject.SetActive(selectedPlanet == null); // 기존 캠페인에서만 챕터 이동 사용
            previousChapter.interactable = chapterIndex > 0; // 이전 챕터가 있을 때만 이동 허용
            nextChapter.interactable = chapterIndex + 1 < chapters.Length; // 다음 챕터가 있을 때만 이동 허용
            for (var i = stageButtons.Count; i < visibleStages.Count; i++) // 부족한 스테이지 버튼만 추가
            { // 스테이지 버튼 연결 시작
                var index = i; // 현재 챕터 안에서 클릭한 자리
                var button = Instantiate(stageTemplate, stageTemplate.transform.parent); // 공통 스테이지 버튼 복제
                button.name = $"StageChoice{i + 1:00}"; // 챕터 내 스테이지 선택 버튼 이름
                button.onClick.AddListener(() => SelectStage(index)); // 실제 스테이지 선택
                stageButtons.Add(button); // 새 챕터에서도 같은 화면 버튼 재사용
            } // 스테이지 버튼 연결 끝
            Render(); // 목록 상태와 선택한 스테이지의 상세 정보 갱신
            if (stageScroll != null) // 스크롤을 갖춘 스테이지 목록 지원
            { // 새 목록의 스크롤 위치 갱신 시작
                LayoutRebuilder.ForceRebuildLayoutImmediate(stageScroll.content); // 실제 활성 스테이지 행의 높이 계산
                var index = selected == null ? 0 : visibleStages.ToList().IndexOf(selected); // 바로 가기에서 선택한 스테이지 순번
                stageScroll.verticalNormalizedPosition = visibleStages.Count > 1 ? 1f - Mathf.Clamp01((float)index / (visibleStages.Count - 1)) : 1f; // 새 목록 첫 줄 또는 지정한 줄 표시
            } // 새 목록의 스크롤 위치 갱신 끝
        } // 챕터 목록 갱신 끝

        private void SelectStage(int index) // 챕터 안에서 실제 스테이지 선택
        { // 스테이지 선택 시작
            if (index < 0 || index >= visibleStages.Count) return; // 비어 있는 버튼 자리의 입력 제외
            selected = visibleStages[index]; // 선택한 스테이지 원본
            reviewing = false; // 새로운 스테이지의 기본 정보부터 확인
            Render(); // 권장 레벨과 보상 표시
        } // 스테이지 선택 끝

        private void BeginReview() // 선택 스테이지 입장 전 저장한 편성 표시
        { // 편성 확인 시작
            if (!StageEntry.IsUnlocked(selected, GameServices.Save.Data)) return; // 접근 가능한 스테이지에서만 편성 확인
            reviewing = true; // 최종 입장 버튼을 갖춘 확인 영역 사용
            Render(); // 실제 저장 편성과 확인 가능 여부 검사
            cancel.Select(); // 뒤쪽 목록에서 확인 창으로 키보드 포커스 이동
        } // 편성 확인 끝

        private void CancelReview() // 최종 입장 단계에서 상세 정보로 복귀
        { // 편성 확인 닫기 시작
            reviewing = false; // 스테이지 상세의 기존 선택 복구
            Render(); // 계속 조작할 기본 버튼 표시
            review.Select(); // 키보드 포커스를 입장 확인을 연 버튼으로 복귀
        } // 편성 확인 닫기 끝

        private void Render() // 현재 선택과 접근 가능 상태를 화면에 표시
        { // 스테이지 상세 갱신 시작
            var save = GameServices.Save.Data; // 해금과 최초 클리어 상태
            var database = GameServices.Data.Database; // 실제 등록한 스테이지와 정산 보상
            for (var i = 0; i < stageButtons.Count; i++) // 챕터의 스테이지 목록 갱신
            { // 목록 행 표시 시작
                var button = stageButtons[i]; // 재사용할 목록 버튼
                button.gameObject.SetActive(i < visibleStages.Count); // 빈 스테이지 자리 감춤
                if (i >= visibleStages.Count) continue; // 미사용 버튼 데이터 설정 생략
                var stage = visibleStages[i]; // 이 자리의 등록 원본
                var state = save.clearedStageIds?.Contains(stage.Id) == true ? "클리어" : StageEntry.IsUnlocked(stage, save) ? "도전 가능" : "잠김"; // 현재 진행 상태
                var number = stage.IsPlanetStage ? stage.StageIndexInPlanet : stage.StageIndexInChapter; // 행성 또는 캠페인 안의 순번
                button.GetComponentInChildren<TMP_Text>(true).text = $"스테이지 {number} · {state}"; // 순서와 접근 상태 표시
                var thumbnail = button.transform.Find("Thumbnail"); // 현재 씬에 조립한 스테이지 그림 참조
                if (thumbnail != null) SetArtwork(thumbnail.GetComponent<Image>(), stage.BattleBackground ?? selectedPlanet?.Portrait); // 스테이지 전투 배경과 행성 그림 연결
                var recommended = button.transform.Find("Recommended"); // 스크롤 카드의 권장 레벨 자리
                if (recommended != null) recommended.GetComponent<TMP_Text>().text = $"권장 Lv. {stage.RecommendedLevel}"; // 각 스테이지의 진입 참고 레벨
                button.interactable = stage != selected; // 선택한 스테이지 표시
            } // 목록 행 표시 끝
            var unlocked = StageEntry.IsUnlocked(selected, save); // 선택한 스테이지의 도전 가능 여부
            stageDetails.text = selected != null ? $"{StageName(selected)}\n권장 Lv. {selected.RecommendedLevel} · 전체 방 {selected.MinRoomCount}~{selected.MaxRoomCount}개" : "스테이지를 선택하세요."; // 선택 원본의 실제 진입 정보
            SetArtwork(stageArtwork, selected?.BattleBackground ?? selectedPlanet?.Portrait); // 상세 정보 위에 실제 전투 배경 표시
            rewardDetails.text = selected != null ? FormatRewards(database, save, selected) : string.Empty; // 같은 보상표의 정산 기준 표시
            review.gameObject.SetActive(!reviewing); // 최종 확인 단계의 조작과 기본 확인 버튼 분리
            review.interactable = unlocked && !reviewing; // 열린 스테이지에서만 편성 확인
            reviewPanel.SetActive(unlocked && reviewing); // 도전 확인 단계 표시
            feedback.text = selected != null && !unlocked ? "아직 열리지 않은 스테이지입니다." : string.Empty; // 잠금 상태의 안내 문구
            if (!reviewing || !unlocked) return; // 편성 확인 전에는 확인 단계에 자료를 표시하지 않음
            if (confirmStage != null) confirmStage.text = stageDetails.text; // 확인하는 도전의 이름과 실제 진입 정보 복사
            if (confirmFeedback != null) confirmFeedback.text = string.Empty; // 새 확인 창에서 이전 오류 초기화
            var valid = PartyFormation.TryCreateSnapshot(database, save, PartyFormation.ReadSavedChoices(save), out var party, out _); // 실제 입장에 쓸 확정 편성 확인
            partyReview.text = valid ? $"메인 {party.main.characterId} · Lv. {party.main.level}\n패시브 {string.Join(" · ", party.passives.Select(slot => slot.characterId))}" // 최종 입장 시 복사할 역할별 캐릭터
                : "파티 편성에서 메인 1명과 패시브 3명을 확정하세요."; // 아직 유효하지 않은 편성 안내
            enter.interactable = valid; // 유효한 편성의 최종 입장 허용
        } // 스테이지 상세 갱신 끝

        private void Enter() // 선택한 스테이지를 확정하고 새 도전 시작
        { // Gameplay 입장 요청 시작
            if (!enter.interactable || !reviewing) return; // 최종 확인 전의 불완전한 입장 차단
            if (!hub.TryStartStage(selected.Id, out var message)) // 스테이지와 현재 확정 편성을 다시 확인
            { // 입장 요청 실패 시작
                Render(); // 변경된 진행과 편성 가능 여부 갱신
                (confirmFeedback != null ? confirmFeedback : feedback).text = message; // 현재 열린 확인 창에 실패 원인 표시
                return; // 허브에서 다시 확인
            } // 입장 요청 실패 끝
            enter.interactable = false; // 같은 도전의 두 번째 입장 요청 방지
            (confirmFeedback != null ? confirmFeedback : feedback).text = "스테이지 준비 중"; // 실제 씬 전환 시작 결과
        } // Gameplay 입장 요청 끝

        internal static string StageName(StageData stage) => stage.IsPlanetStage // 행성과 기존 캠페인의 순번 표기 기준
            ? $"스테이지 {stage.StageIndexInPlanet:00}" : $"스테이지 {stage.ChapterNumber}-{stage.StageIndexInChapter:00}"; // 플레이어에게 공개하는 도전 이름

        internal static void SetArtwork(Image image, Sprite sprite) // 미리보기 이미지와 표시 여부 갱신
        { // 그림 원본 변경 시작
            if (image == null) return; // 선택 이미지가 없는 이전 씬 지원
            image.sprite = sprite; // 표시할 실제 원본 연결
            image.enabled = sprite != null; // 미등록 그림 자리의 흰 배경 방지
            if (sprite != null && image.TryGetComponent<AspectRatioFitter>(out var fitter)) fitter.aspectRatio = sprite.rect.width / sprite.rect.height; // 자르는 미리보기의 크기 비율 적용
        } // 그림 원본 변경 끝

        private static string FormatRewards(GameDatabase database, SaveData save, StageData stage) // 스테이지 정산과 같은 원본 사용
        { // 클리어 보상 문구 시작
            var value = database.GetReward(stage.RewardTableId)?.Values ?? RewardSettlement.DefaultStage; // 실제 정산의 데이터와 기본값
            var first = save.clearedStageIds?.Contains(stage.Id) == true ? "최초 보상 수령 완료" // 이전 클리어의 최초 보상 상태
                : $"최초 클리어 · GrowthCurrency +{value.FirstClearBonus}"; // 처음 달성하면 지급할 성장 재화
            return $"클리어 보상 · EXP {value.Experience} / GrowthCurrency {value.GrowthCurrency}\n{first}"; // 경험치와 영구 성장 재화 안내
        } // 클리어 보상 문구 끝
    } // 스테이지 패널 끝
} // 스테이지 화면 영역 끝

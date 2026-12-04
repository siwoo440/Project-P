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
        [SerializeField] private TMP_Text chapterTitle; // 표시 중인 챕터 번호
        [SerializeField] private Button previousChapter; // 앞 챕터 목록
        [SerializeField] private Button nextChapter; // 다음 챕터 목록
        [SerializeField] private Button stageTemplate; // 스테이지 목록의 버튼 원본
        [SerializeField] private TMP_Text stageDetails; // 권장 레벨과 전체 방 수
        [SerializeField] private TMP_Text rewardDetails; // 정산에 사용하는 실제 스테이지 보상
        [SerializeField] private Button review; // 선택한 스테이지의 편성 확인
        [SerializeField] private GameObject reviewPanel; // 입장 전 편성 확인 영역
        [SerializeField] private TMP_Text partyReview; // 저장한 메인과 패시브 목록
        [SerializeField] private TMP_Text feedback; // 잠금·편성 오류·전환 결과
        [SerializeField] private Button cancel; // 편성 확인에서 스테이지 상세로 복귀
        [SerializeField] private Button enter; // 확정한 스테이지의 새 도전 시작

        private readonly List<Button> stageButtons = new List<Button>(); // 챕터 목록에 재사용할 스테이지 버튼
        private IGrouping<int, StageData>[] chapters = Array.Empty<IGrouping<int, StageData>>(); // 챕터별 스테이지 원본 묶음
        private StageData[] visibleStages = Array.Empty<StageData>(); // 선택한 챕터의 스테이지
        private StageData selected; // 입장을 검토하는 스테이지
        private int chapterIndex; // 표시 중인 챕터 위치
        private bool reviewing; // 최종 입장 전 편성 확인 여부

        private void Awake() // 목록·확인·입장 버튼에 조작 연결
        { // 스테이지 조작 초기화 시작
            previousChapter.onClick.AddListener(() => BrowseChapter(-1)); // 이전 챕터
            nextChapter.onClick.AddListener(() => BrowseChapter(1)); // 다음 챕터
            review.onClick.AddListener(BeginReview); // 선택한 스테이지의 확정 파티 확인
            cancel.onClick.AddListener(CancelReview); // 스테이지 상세로 돌아가기
            enter.onClick.AddListener(Enter); // 선택 결과를 확정하여 Gameplay 시작
        } // 스테이지 조작 초기화 끝

        private void OnEnable() // 허브 진입 시 실제 카탈로그와 진행으로 갱신
        { // 챕터와 스테이지 표시 시작
            var previous = chapters.Length > 0 ? chapters[chapterIndex].Key : Math.Max(1, GameServices.Save.Data.currentChapter); // 현재 진행 또는 앞서 열었던 챕터
            chapters = GameServices.Data.Database.Stages.Where(stage => stage != null && stage.ChapterNumber > 0) // 실제로 정리된 챕터의 등록 스테이지
                .OrderBy(stage => stage.ChapterNumber).ThenBy(stage => stage.StageIndexInChapter).GroupBy(stage => stage.ChapterNumber).ToArray(); // 챕터와 스테이지 순번 기준 분류
            chapterIndex = Math.Max(0, Array.FindIndex(chapters, chapter => chapter.Key == previous)); // 현재 표시할 챕터 위치
            selected = null; // 목록을 다시 열 때 새 스테이지 선택 대기
            reviewing = false; // 이전 선택의 최종 확인 상태 초기화
            RefreshChapter(); // 현재 챕터의 버튼과 보상 미리보기 갱신
        } // 챕터와 스테이지 표시 끝

        public void ReviewStage(string stageId) // 기존 바로 가기에서 공통 입장 확인 사용
        { // 지정 스테이지 선택 시작
            var index = Array.FindIndex(chapters, chapter => chapter.Any(stage => stage.Id == stageId)); // 바로 가기가 지정한 스테이지의 소속
            if (index < 0) return; // 등록하지 않은 스테이지의 바로 가기 방지
            chapterIndex = index; // 해당 스테이지의 챕터 열기
            selected = chapters[index].First(stage => stage.Id == stageId); // 해당 챕터에서 지정한 스테이지 선택
            reviewing = StageEntry.IsUnlocked(selected, GameServices.Save.Data); // 잠금 규칙을 적용한 파티 확인
            RefreshChapter(); // 해당 목록과 편성 확인 표시
        } // 지정 스테이지 선택 끝

        private void BrowseChapter(int direction) // 앞뒤 챕터 전환
        { // 챕터 선택 이동 시작
            var index = chapterIndex + direction; // 새로 표시할 챕터 위치
            if (index < 0 || index >= chapters.Length) return; // 실제 등록 범위 안의 챕터만 이동
            chapterIndex = index; // 해당 챕터 열기
            selected = null; // 이전 챕터의 스테이지 해제
            reviewing = false; // 새 선택을 위한 확인 단계 초기화
            RefreshChapter(); // 새 챕터 목록 표시
        } // 챕터 선택 이동 끝

        private void RefreshChapter() // 현재 챕터의 스테이지 배열과 버튼 구성
        { // 챕터 목록 갱신 시작
            visibleStages = chapters.Length > 0 ? chapters[chapterIndex].ToArray() : Array.Empty<StageData>(); // 현재 챕터에 등록한 스테이지
            chapterTitle.text = chapters.Length > 0 ? $"챕터 {chapters[chapterIndex].Key}" : "등록된 챕터 없음"; // 선택한 챕터 이름
            previousChapter.interactable = chapterIndex > 0; // 이전 챕터가 있을 때만 이동 허용
            nextChapter.interactable = chapterIndex + 1 < chapters.Length; // 다음 챕터가 있을 때만 이동 허용
            for (var i = stageButtons.Count; i < visibleStages.Length; i++) // 부족한 스테이지 버튼만 추가
            { // 스테이지 버튼 연결 시작
                var index = i; // 현재 챕터 안에서 클릭한 자리
                var button = Instantiate(stageTemplate, stageTemplate.transform.parent); // 공통 스테이지 버튼 복제
                button.name = $"StageChoice{i + 1:00}"; // 챕터 내 스테이지 선택 버튼 이름
                button.onClick.AddListener(() => SelectStage(index)); // 실제 스테이지 선택
                stageButtons.Add(button); // 새 챕터에서도 같은 화면 버튼 재사용
            } // 스테이지 버튼 연결 끝
            Render(); // 목록 상태와 선택한 스테이지의 상세 정보 갱신
        } // 챕터 목록 갱신 끝

        private void SelectStage(int index) // 챕터 안에서 실제 스테이지 선택
        { // 스테이지 선택 시작
            if (index >= visibleStages.Length) return; // 비어 있는 버튼 자리의 입력 제외
            selected = visibleStages[index]; // 선택한 스테이지 원본
            reviewing = false; // 새로운 스테이지의 기본 정보부터 확인
            Render(); // 권장 레벨과 보상 표시
        } // 스테이지 선택 끝

        private void BeginReview() // 선택 스테이지 입장 전 저장한 편성 표시
        { // 편성 확인 시작
            if (!StageEntry.IsUnlocked(selected, GameServices.Save.Data)) return; // 접근 가능한 스테이지에서만 편성 확인
            reviewing = true; // 최종 입장 버튼을 갖춘 확인 영역 사용
            Render(); // 실제 저장 편성과 확인 가능 여부 검사
        } // 편성 확인 끝

        private void CancelReview() // 최종 입장 단계에서 상세 정보로 복귀
        { // 편성 확인 닫기 시작
            reviewing = false; // 스테이지 상세의 기존 선택 복구
            Render(); // 계속 조작할 기본 버튼 표시
        } // 편성 확인 닫기 끝

        private void Render() // 현재 선택과 접근 가능 상태를 화면에 표시
        { // 스테이지 상세 갱신 시작
            var save = GameServices.Save.Data; // 해금과 최초 클리어 상태
            var database = GameServices.Data.Database; // 실제 등록한 스테이지와 정산 보상
            for (var i = 0; i < stageButtons.Count; i++) // 챕터의 스테이지 목록 갱신
            { // 목록 행 표시 시작
                var button = stageButtons[i]; // 재사용할 목록 버튼
                button.gameObject.SetActive(i < visibleStages.Length); // 빈 스테이지 자리 감춤
                if (i >= visibleStages.Length) continue; // 미사용 버튼 데이터 설정 생략
                var stage = visibleStages[i]; // 이 자리의 등록 원본
                var state = save.clearedStageIds?.Contains(stage.Id) == true ? "클리어" : StageEntry.IsUnlocked(stage, save) ? "도전 가능" : "잠김"; // 현재 진행 상태
                button.GetComponentInChildren<TMP_Text>(true).text = $"스테이지 {stage.StageIndexInChapter} · {state}"; // 순서와 접근 상태 표시
                button.interactable = stage != selected; // 선택한 스테이지 표시
            } // 목록 행 표시 끝
            var unlocked = StageEntry.IsUnlocked(selected, save); // 선택한 스테이지의 도전 가능 여부
            stageDetails.text = selected != null ? $"{selected.Id}\n권장 Lv. {selected.RecommendedLevel} · 전체 방 {selected.MinRoomCount}~{selected.MaxRoomCount}개" : "스테이지를 선택하세요."; // 선택 원본의 실제 진입 정보
            rewardDetails.text = selected != null ? FormatRewards(database, save, selected) : string.Empty; // 같은 보상표의 정산 기준 표시
            review.gameObject.SetActive(!reviewing); // 최종 확인 단계의 조작과 기본 확인 버튼 분리
            review.interactable = unlocked && !reviewing; // 열린 스테이지에서만 편성 확인
            reviewPanel.SetActive(unlocked && reviewing); // 도전 확인 단계 표시
            feedback.text = selected != null && !unlocked ? "아직 열리지 않은 스테이지입니다." : string.Empty; // 잠금 상태의 안내 문구
            if (!reviewing || !unlocked) return; // 편성 확인 전에는 확인 단계에 자료를 표시하지 않음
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
                feedback.text = message; // 실패 원인 표시
                return; // 허브에서 다시 확인
            } // 입장 요청 실패 끝
            enter.interactable = false; // 같은 도전의 두 번째 입장 요청 방지
            feedback.text = "스테이지 준비 중"; // 실제 씬 전환 시작 결과
        } // Gameplay 입장 요청 끝

        private static string FormatRewards(GameDatabase database, SaveData save, StageData stage) // 스테이지 정산과 같은 원본 사용
        { // 클리어 보상 문구 시작
            var value = database.GetReward(stage.RewardTableId)?.Values ?? RewardSettlement.DefaultStage; // 실제 정산의 데이터와 기본값
            var first = save.clearedStageIds?.Contains(stage.Id) == true ? "최초 보상 수령 완료" // 이전 클리어의 최초 보상 상태
                : $"최초 클리어 · GrowthCurrency +{value.FirstClearBonus}"; // 처음 달성하면 지급할 성장 재화
            return $"클리어 보상 · EXP {value.Experience} / GrowthCurrency {value.GrowthCurrency}\n{first}"; // 경험치와 영구 성장 재화 안내
        } // 클리어 보상 문구 끝
    } // 스테이지 패널 끝
} // 스테이지 화면 영역 끝

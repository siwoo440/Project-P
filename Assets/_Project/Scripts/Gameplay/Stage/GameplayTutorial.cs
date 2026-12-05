using System; // 조작 목록과 저장 오류 분류
using System.Collections.Generic; // 경로의 현재 칸 목록
using System.IO; // 파일 쓰기 오류
using ProjectP.Core; // 실제 프로필 진행 기록
using ProjectP.Data; // 완료한 조작 목록
using ProjectP.Gameplay.Puzzle; // 보석 입력과 발동 이벤트
using TMPro; // 튜토리얼 문구와 보드 피드백
using UnityEngine; // 같은 씬에 배치한 화면
using UnityEngine.UI; // 안내 열기와 닫기 버튼

namespace ProjectP.Gameplay.Stage // 조작 안내 영역
{ // 튜토리얼 영역 시작
    public sealed class GameplayTutorial : MonoBehaviour // 성공한 입력별 진행과 보드 피드백
    { // 튜토리얼 화면 시작
        [SerializeField] private GameObject panel; // 도전 중 열고 닫는 안내 패널
        [SerializeField] private Button open; // 조작 안내 다시 열기
        [SerializeField] private Button close; // 현재 안내 접기
        [SerializeField] private TMP_Text lesson; // 남은 조작과 진행 숫자
        [SerializeField] private TMP_Text feedback; // 선택과 효과의 현재 상태
        private PuzzleManager puzzle; // 실제 조작을 실행하는 보드
        private bool recordActions; // 첫 스테이지 조작을 기록할 상태
        private int previousLength; // 되돌리기 판별용 최근 경로 길이
        private bool resolving; // 낙하를 기다리는 확정 경로
        private GemType? createdGem; // 보충을 마친 뒤 표시할 보석 종류
        private bool wasFever; // 같은 피버의 연속 턴에서 발동 재표시 제한

        private static readonly (TutorialAction Action, string Hint)[] Lessons = // 조작 순서와 사용 방법
        { // 연습 항목 목록 시작
            (TutorialAction.Move, "이동 버튼으로 연결된 방에 들어가세요."), // 탐험 첫 이동
            (TutorialAction.Target, "전투 위쪽의 적 카드를 눌러 공격 대상을 고르세요."), // 공격 대상 선택
            (TutorialAction.Connect, "보석 두 개 이상을 이어 보드 안에서 놓으세요."), // 유효한 경로 확정
            (TutorialAction.Cancel, "드래그 중 보드 밖에서 놓거나 Esc로 취소하세요."), // 확정 전 입력 취소
            (TutorialAction.Backtrack, "이전 보석 위로 돌아가서 경로를 줄이세요."), // 연결 경로 되돌리기
            (TutorialAction.Pass, "턴 넘기기로 보석을 쓰지 않고 턴을 마치세요."), // 턴 소비
            (TutorialAction.Skill, "오른쪽의 사용 가능한 대표 스킬을 누르세요."), // 대표 스킬 사용
            (TutorialAction.Special, "같은 종류 5개를 연속으로 이어 강화 보석을 만드세요."), // 강화 보석 생성
            (TutorialAction.Fever, "경로를 확정해 상단 피버 게이지를 채우세요.") // 피버 발동까지 충전
        }; // 연습 항목 목록 끝

        public void Initialize(PuzzleManager source, StageManager stage) // 새 도전과 이어하기의 안내 표시
        { // 튜토리얼 초기화 시작
            puzzle = source; // 일반 도전과 공유할 보드
            recordActions = stage?.Session.stageId == "STAGE_PROTO_01"; // 첫 스테이지에서만 조작 숙련 확인
            open.gameObject.SetActive(stage != null); // 실제 도전에만 안내 버튼 표시
            panel.SetActive(recordActions && GameServices.Save.Settings.autoTutorial && GameServices.Save.Data.tutorialActions != TutorialAction.All); // 옵션에서 허용한 미완료 조작 자동 표시
            open.onClick.AddListener(() => panel.SetActive(!panel.activeSelf)); // 현재 안내 열기 또는 접기
            close.onClick.AddListener(() => panel.SetActive(false)); // 진행을 보존하고 화면 숨김
            puzzle.ConnectionChanged += OnConnectionChanged; // 실제 선택과 되돌리기 감지
            puzzle.ConnectionCanceled += OnConnectionCanceled; // 실제 입력 취소 감지
            puzzle.ConnectionConfirmed += OnConnectionConfirmed; // 실제 경로 확정 감지
            puzzle.EffectsResolved += OnEffectsResolved; // 강화 보석의 사용과 생성 예정 감지
            puzzle.BoardChanged += OnBoardChanged; // 다음 턴이 열리기 전 보충 완료 감지
            puzzle.TurnPassed += OnTurnPassed; // 실제 턴 넘기기 감지
            puzzle.TurnStarted += OnTurnStarted; // 실제 피버 시작 감지
            RefreshLesson(); // 저장된 진행에 맞춰 다음 조작 표시
        } // 튜토리얼 초기화 끝

        private void OnDestroy() // 씬 종료 시 보드 구독 정리
        { // 이벤트 연결 해제 시작
            if (puzzle == null) return; // 초기화되지 않은 화면 제외
            puzzle.ConnectionChanged -= OnConnectionChanged; // 선택과 되돌리기 연결 해제
            puzzle.ConnectionCanceled -= OnConnectionCanceled; // 취소 연결 해제
            puzzle.ConnectionConfirmed -= OnConnectionConfirmed; // 경로 확정 연결 해제
            puzzle.EffectsResolved -= OnEffectsResolved; // 보석 효과 연결 해제
            puzzle.BoardChanged -= OnBoardChanged; // 보충 완료 연결 해제
            puzzle.TurnPassed -= OnTurnPassed; // 턴 넘기기 연결 해제
            puzzle.TurnStarted -= OnTurnStarted; // 피버 발동 연결 해제
        } // 이벤트 연결 해제 끝

        public void Record(TutorialAction action) // 성공한 조작의 영구 튜토리얼 진행 저장
        { // 조작 저장 시작
            if (!recordActions || (GameServices.Save.Data.tutorialActions & action) == action) return; // 첫 스테이지의 새 성공만 저장
            var save = GameServices.Save; // 프로필의 실제 저장 서비스
            var candidate = save.CopyForUpdate(); // 현재 전투를 기록하지 않고 기존 체크포인트를 그대로 복사
            candidate.tutorialActions |= action; // 이번에 성공한 조작 추가
            try // 튜토리얼 진행과 기존 파일의 원자적 교체
            { // 파일 저장 시작
                save.Commit(candidate); // 성공한 조작을 프로필에 저장
            } // 파일 저장 끝
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) // 재시도할 수 있는 파일 오류
            { // 실패 기록 시작
                Debug.LogWarning($"조작 안내 저장 실패 · {error.GetType().Name}"); // 같은 조작에서 다시 저장할 진행 오류
            } // 실패 기록 끝
            RefreshLesson(); // 저장으로 확정한 조작만 진행에 반영
        } // 조작 저장 끝

        private void RefreshLesson() // 완료 수와 다음 조작 표시
        { // 다음 단계 계산 시작
            var progress = GameServices.Save.Data.tutorialActions; // 실제 완료한 조작의 집합
            var completed = 0; // 저장된 완료 조작 수
            var next = ""; // 가장 먼저 남은 조작 문구
            foreach (var (action, hint) in Lessons) // 표시 순서대로 완료 확인
            { // 조작 결과 조회 시작
                if ((progress & action) != 0) completed++; // 이전에 완료한 조작 수 계산
                else if (next.Length == 0) next = hint; // 가장 먼저 남은 조작의 설명 선택
            } // 조작 결과 조회 끝
            lesson.text = next.Length == 0 ? "조작 연습 완료\n같은 종류 5개로 강화 보석을 만들고 피버를 채우세요." : $"{completed}/{Lessons.Length} · {next}"; // 완료 또는 이어갈 행동 표시
        } // 다음 단계 계산 끝

        private void OnConnectionChanged(IReadOnlyList<BoardPosition> path) // 경로를 추가하거나 돌아간 실제 입력
        { // 선택 상태 표시 시작
            var backtracked = path.Count < previousLength; // 경로 길이가 감소한 되돌리기
            previousLength = path.Count; // 다음 이동의 비교 기준
            if (backtracked) Record(TutorialAction.Backtrack); // 유효한 되돌리기 완료
            ShowFeedback(backtracked ? $"되돌리기 · {path.Count}개" : $"보석 {path.Count}개 연결"); // 선택 수와 되돌리기 피드백
        } // 선택 상태 표시 끝

        private void OnConnectionCanceled() // 보드 밖 또는 취소 키의 경로 중단
        { // 취소 처리 시작
            previousLength = 0; // 다음 조작의 비교값 초기화
            Record(TutorialAction.Cancel); // 실제 취소 성공을 조작 목록에 추가
            ShowFeedback("연결 취소"); // 턴을 유지한 취소 결과 표시
        } // 취소 처리 끝

        private void OnConnectionConfirmed(IReadOnlyList<BoardPosition> path) // 유효한 경로의 제거 시작
        { // 확정 처리 시작
            previousLength = 0; // 다음 조작의 비교값 초기화
            resolving = true; // 턴 넘기기와 다른 보드 변경을 기록
            if (path.Count > 1) Record(TutorialAction.Connect); // 단독 클릭과 구분한 연결 기록
            var isRainbow = puzzle.Board[path[0]] == GemType.Rainbow; // 무지개 스킬 경로 확인
            ShowFeedback(isRainbow ? path.Count == 1 ? "무지개 클릭 스킬" : "무지개 필살기" : $"보석 {path.Count}개 확정 · 제거 중"); // 확정한 행동의 피드백
        } // 확정 처리 끝

        private void OnEffectsResolved(EffectSummary summary) // 강화 보석의 발동과 생성 정보
        { // 특수 효과 감지 시작
            createdGem = summary.CreatedSpecial; // 낙하와 보충 이후 표시할 보석 종류
            foreach (var effect in summary.Events) // 경로에서 발동한 효과 원인 확인
            { // 강화 보석 효과 조회 시작
                if (effect.Source != EffectSource.Special) continue; // 일반 및 연속 강화 효과 제외
                ShowFeedback("강화 보석 발동"); // 실제 사용한 강화 보석의 표시
                return; // 같은 경로 안내 한 번 표시
            } // 강화 보석 효과 조회 끝
        } // 특수 효과 감지 끝

        private void OnBoardChanged(Board board) // 실제 낙하와 보충을 끝낸 보드 수신
        { // 보충 완료 피드백 시작
            if (!resolving) return; // 경로 처리 없는 턴 넘기기 제외
            resolving = false; // 확정 경로의 처리 종료
            if (createdGem.HasValue && createdGem != GemType.Rainbow) Record(TutorialAction.Special); // 실제 강화 보석 생성만 튜토리얼 완료 기록
            var result = createdGem switch // 생성한 보석에 따른 안내 문구
            { // 안내 문구 선택 시작
                GemType.Rainbow => "보충 완료 · 무지개 보석 생성", // 일곱 개 연결의 무지개 보상
                null => "보충 완료", // 새 강화 보석이 없는 경우
                _ => "보충 완료 · 강화 보석 생성" // 기존 강화 보석 결과
            }; // 안내 문구 선택 끝
            ShowFeedback(result); // 최종 보드 상태 피드백
            createdGem = null; // 다음 경로의 생성 기록 초기화
        } // 보충 완료 피드백 끝

        private void OnTurnPassed() // 보석 사용 없이 실제 턴 소비
        { // 턴 넘기기 표시 시작
            Record(TutorialAction.Pass); // 유효한 턴 넘기기 완료
            ShowFeedback("턴 넘김"); // 보드 변경 없이 턴을 마친 결과
        } // 턴 넘기기 표시 끝

        private void OnTurnStarted(int number) // 준비된 피버의 실제 적용 시점
        { // 피버 표시 처리 시작
            var fever = puzzle.FeverTurnsRemaining > 0; // 새 턴에서 적용된 피버 여부
            if (fever && (!wasFever || number == 1)) // 같은 보드의 첫 피버 적용
            { // 피버 발동 표시 시작
                Record(TutorialAction.Fever); // 실제 피버 발동 조작 완료
                ShowFeedback("피버 발동"); // 보드 하단에 발동 표시
            } // 피버 발동 표시 끝
            wasFever = fever; // 연속 피버의 중복 감지 제한
        } // 피버 표시 처리 끝

        private void ShowFeedback(string message) // 일시적인 조작 피드백 표시
        { // 조작 문구 표시 시작
            feedback.text = message; // 현재 보드 조작 상태
            CancelInvoke(nameof(ClearFeedback)); // 이전 조작의 지우기 예약 취소
            Invoke(nameof(ClearFeedback), 2f); // 새 조작이 없으면 문구를 지울 시점
        } // 조작 문구 표시 끝

        private void ClearFeedback() => feedback.text = ""; // 지속되는 보드 안내 제거
    } // 튜토리얼 화면 끝
} // 조작 안내 영역 끝

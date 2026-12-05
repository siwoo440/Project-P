using System; // 조작 목록과 저장 오류 분류
using System.Collections.Generic; // 경로의 현재 칸 목록
using System.IO; // 파일 쓰기 오류
using ProjectP.Core; // 실제 프로필 진행 기록
using ProjectP.Data; // 완료한 조작 목록
using ProjectP.Gameplay.Puzzle; // 보석 입력과 발동 이벤트
using ProjectP.UI; // 리아와 손 시범이 있는 첫 플레이 화면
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
        [SerializeField] private FirstPlayCoach coach; // 새 게임에서 표시할 리아 말풍선
        [SerializeField] private BoardView guideBoard; // 손 시범과 보석 좌표 연결
        private PuzzleManager puzzle; // 실제 조작을 실행하는 보드
        private bool recordActions; // 첫 스테이지 조작을 기록할 상태
        private int previousLength; // 되돌리기 판별용 최근 경로 길이
        private bool resolving; // 낙하를 기다리는 확정 경로
        private GemType? createdGem; // 보충을 마친 뒤 표시할 보석 종류
        private bool wasFever; // 같은 피버의 연속 턴에서 발동 재표시 제한
        private float firstFeverUntil; // 첫 피버 발동의 짧은 설명을 유지할 시간
        private bool firstPlay; // 실제 스테이지에서 진행 중인 새 게임 안내
        private int bonusBefore; // 보석 확정 전 다음 턴의 행동력 증가량
        private FirstPlayStep pendingPath; // 보충이 끝난 뒤 한 번에 저장할 학습 성공
        private readonly List<BoardPosition> route = new List<BoardPosition>(); // 현재 보드에서 가능한 시범 경로
        private readonly List<Vector3> points = new List<Vector3>(); // 화면에 손을 그릴 재사용 좌표
        private readonly Dictionary<(int length, GemType? kind), BoardPosition[]> routeCache = new Dictionary<(int length, GemType? kind), BoardPosition[]>(); // 같은 보드에서 경로 조건별 탐색 결과 보관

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
            firstPlay = stage != null && FirstPlayProgress.Enabled; // 기존 프로필과 별개인 새 게임 조작 안내
            if (firstPlay) FirstPlayProgress.Record(FirstPlayStep.Enter); // 실제 Gameplay의 스테이지 초기화 완료
            recordActions = stage?.Session.stageId == "STAGE_PROTO_01"; // 첫 스테이지에서만 조작 숙련 확인
            open.gameObject.SetActive(stage != null); // 실제 도전에만 안내 버튼 표시
            panel.SetActive(!firstPlay && recordActions && GameServices.Save.Settings.autoTutorial && GameServices.Save.Data.tutorialActions != TutorialAction.All); // 이전 프로필에만 기존 조작 안내 표시
            open.onClick.AddListener(ToggleGuide); // 해당 프로필의 진행 안내 열기 또는 접기
            close.onClick.AddListener(() => panel.SetActive(false)); // 진행을 보존하고 화면 숨김
            puzzle.ConnectionChanged += OnConnectionChanged; // 실제 선택과 되돌리기 감지
            puzzle.ConnectionCanceled += OnConnectionCanceled; // 실제 입력 취소 감지
            puzzle.ConnectionCanceledByPlayer += OnExplicitCancel; // 보드 밖 놓기와 취소 키만 별도 학습으로 감지
            puzzle.ConnectionConfirmed += OnConnectionConfirmed; // 실제 경로 확정 감지
            puzzle.EffectsResolved += OnEffectsResolved; // 강화 보석의 사용과 생성 예정 감지
            puzzle.RainbowSkillActivated += OnRainbowSkillActivated; // 확정한 무지개 클릭과 필살기 조작 감지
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
            puzzle.ConnectionCanceledByPlayer -= OnExplicitCancel; // 명시적인 취소 기록 해제
            puzzle.ConnectionConfirmed -= OnConnectionConfirmed; // 경로 확정 연결 해제
            puzzle.EffectsResolved -= OnEffectsResolved; // 보석 효과 연결 해제
            puzzle.RainbowSkillActivated -= OnRainbowSkillActivated; // 무지개 조작 기록 해제
            puzzle.BoardChanged -= OnBoardChanged; // 보충 완료 연결 해제
            puzzle.TurnPassed -= OnTurnPassed; // 턴 넘기기 연결 해제
            puzzle.TurnStarted -= OnTurnStarted; // 피버 발동 연결 해제
        } // 이벤트 연결 해제 끝

        public void Record(TutorialAction action) // 성공한 조작의 영구 튜토리얼 진행 저장
        { // 조작 저장 시작
            if (firstPlay) FirstPlayProgress.Record(action switch // 정식 조작의 성공만 새 안내 단계에 기록
            { // 기존 조작과 새 학습 단계 대응 시작
                TutorialAction.Move => FirstPlayStep.Move, // 실제 방 이동 성공
                TutorialAction.Target => FirstPlayStep.Target, // 생존 적 선택 성공
                TutorialAction.Backtrack => FirstPlayStep.Backtrack, // 경로 되돌리기 성공
                TutorialAction.Pass => FirstPlayStep.Pass, // 실제 턴 넘기기 성공
                TutorialAction.Skill => FirstPlayStep.Skill, // 대표 스킬 사용 성공
                TutorialAction.Fever => FirstPlayStep.Fever, // 충전 이후 실제 피버 시작
                _ => FirstPlayStep.None // 별도 완료 시점에서 처리하는 항목
            }); // 기존 조작과 새 학습 단계 대응 끝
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

        private void ToggleGuide() // 새 안내를 열거나 기존 조작 패널을 접는 버튼
        { // 도움말 입력 시작
            if (!firstPlay || coach == null) // 기존 프로필의 아홉 조작 안내
            { // 이전 조작 안내 전환 시작
                panel.SetActive(!panel.activeSelf); // 기존 패널 토글 유지
                return; // 새 게임 진행 상태는 건드리지 않음
            } // 이전 조작 안내 전환 끝
            if (coach.IsVisible) coach.Dismiss(); // 진행 기록을 유지하면서 안내 닫기
            else coach.Resume(); // 화면의 다음 학습 단계 다시 열기
        } // 도움말 입력 끝

        internal void RecordAppliedGem(GemEffectKind kind) // 실제 적용된 피해·회복·행동 지연의 학습 기록
        { // 보석 효과 저장 준비 시작
            if (!firstPlay || !resolving) return; // 확정한 연습 경로의 효과만 기록
            pendingPath |= kind switch // 보충이 끝나면 확정할 실제 효과
            { // 속성 효과 분류 시작
                GemEffectKind.PhysicalDamage => FirstPlayStep.Physical, // 물리 보석의 실제 피해
                GemEffectKind.MagicDamage => FirstPlayStep.Magic, // 마법 보석의 실제 피해
                GemEffectKind.Heal => FirstPlayStep.Heal, // 실제로 늘어난 체력
                GemEffectKind.Delay => FirstPlayStep.Chaos, // 실제로 늘어난 적 행동 턴
                _ => FirstPlayStep.None // 전투 외 보드 효과는 별도 처리
            }; // 속성 효과 분류 끝
        } // 보석 효과 저장 준비 끝

        private void OnRainbowSkillActivated(bool ultimate) // 확정된 무지개 보석의 실제 사용
        { // 무지개 결과 저장 준비 시작
            if (firstPlay && resolving) pendingPath |= ultimate ? FirstPlayStep.RainbowUltimate : FirstPlayStep.RainbowClick; // 보충 후 확정할 무지개 기술 종류
        } // 무지개 결과 저장 준비 끝

        internal bool CanShowFirstPlay => firstPlay && coach != null && coach.CanShow; // 통합 안내가 가능한 현재 화면인지 확인

        internal void HideFirstPlay() => coach?.Hide(); // 상점 외 결과나 공통 모달에서 시범 감춤

        internal void ShowFirstPlay(FirstPlayLesson page, Component target = null, RectTransform context = null) => coach.Show(page, (RectTransform)target?.transform, context: context); // 정식 HUD 조작 대상과 보조 정보의 위치 표시

        internal void ShowBattleGuide(Component target, RectTransform intent, Button pass, RectTransform actionPoints, Button skill, Component fever, Button rainbow, bool canHeal) // 현재 전투에서 할 수 있는 다음 학습 표시
        { // 전투 학습 선택 시작
            if (!puzzle.CanAct) // 낙하와 적의 턴에는 보드 위 시범을 멈춤
            { // 조작 불가 안내 처리 시작
                HideFirstPlay(); // 입력이 잠긴 동안 손과 말풍선 숨김
                return; // 실제 플레이어 턴에만 도움말 표시
            } // 조작 불가 안내 처리 끝
            if (Time.unscaledTime < firstFeverUntil) ShowFirstPlay(FirstPlayLesson.Fever, fever); // 실제 첫 발동에서는 화면 반응과 피버 설명을 함께 표시
            else if (!FirstPlayProgress.Has(FirstPlayStep.Target)) ShowFirstPlay(FirstPlayLesson.Target, target, intent); // 생존 적과 남은 행동 턴 안내
            else if (!FirstPlayProgress.Has(FirstPlayStep.Connect)) ShowRoute(FirstPlayLesson.Connect, 2, GemType.Physical); // 같은 물리 보석 두 칸을 잇는 방법
            else if (!FirstPlayProgress.Has(FirstPlayStep.Backtrack | FirstPlayStep.Cancel)) ShowRoute(FirstPlayLesson.Correct, 2); // 실제 되돌리기와 취소 조작 연습
            else if (!FirstPlayProgress.Has(FirstPlayStep.Pass)) ShowFirstPlay(FirstPlayLesson.Pass, pass, actionPoints); // 행동력과 입력 없이 턴을 넘기는 방법
            else if (TryShowGemLesson(canHeal)) return; // 현재 시도할 수 있는 보석 속성 학습
            else if (!FirstPlayProgress.Has(FirstPlayStep.Skill) && skill != null) ShowFirstPlay(FirstPlayLesson.Skill, skill); // 쓸 수 있는 대표 스킬에서만 안내
            else if (TryShowComboLesson()) return; // 새로 이을 수 있는 콤보와 강화에만 시범 표시
            else if (TryShowRainbowLesson(rainbow)) return; // 생성과 두 기술의 유효한 경로 표시
            else if (!FirstPlayProgress.Has(FirstPlayStep.Fever)) ShowFirstPlay(FirstPlayLesson.Fever, fever); // 아직 열지 않은 피버의 세로 게이지 안내
            else HideFirstPlay(); // 상황에 맞는 학습을 모두 완료한 뒤 보드 해방
        } // 전투 학습 선택 끝

        private bool TryShowComboLesson() // 현재 보드에서 가능한 콤보 또는 강화 시범 확인
        { // 콤보 경로 검사 시작
            var length = FirstPlayProgress.Has(FirstPlayStep.Combo) ? 5 : 4; // 남은 학습의 최소 연결 길이
            if (FirstPlayProgress.Has(FirstPlayStep.Combo | FirstPlayStep.Enhanced) || !FindRoute(length, null)) return false; // 이미 완료했거나 경로가 없으면 다음 보드까지 대기
            ShowRoute(FirstPlayLesson.Combo, length); // 실제로 이을 수 있는 경로의 안내
            return true; // 콤보 시범을 그린 프레임
        } // 콤보 경로 검사 끝

        private bool TryShowRainbowLesson(Button skill) // 현재 보드에서 가능한 무지개 생성·소비 시범 확인
        { // 무지개 경로 검사 시작
            if (FirstPlayProgress.Has(FirstPlayStep.RainbowCreated | FirstPlayStep.RainbowClick | FirstPlayStep.RainbowUltimate)) return false; // 무지개 기술의 학습이 모두 끝난 경우
            var length = !FirstPlayProgress.Has(FirstPlayStep.RainbowUltimate) && FindRoute(3, GemType.Rainbow) ? 3 // 실제 연결 가능한 필살기 시범
                : !FirstPlayProgress.Has(FirstPlayStep.RainbowClick) && FindRoute(1, GemType.Rainbow) ? 1 // 실제 눌러 쓸 수 있는 한 보석 시범
                : ChainBonus.RainbowSpawnLength; // 사용할 경로가 없을 때의 새 무지개 생성 시범
            var kind = length < ChainBonus.RainbowSpawnLength ? GemType.Rainbow : (GemType?)null; // 시범에 필요한 무지개 또는 같은 일반 속성
            if (!FindRoute(length, kind)) return false; // 다음 보드에서 가능한 무지개 경로까지 대기
            ShowRoute(FirstPlayLesson.Rainbow, length, kind, (RectTransform)skill?.transform); // 보석과 무지개 기술을 고르는 버튼 소개
            return true; // 무지개 시범을 그린 프레임
        } // 무지개 경로 검사 끝

        private bool TryShowGemLesson(bool canHeal) // 아직 효과를 적용하지 않은 보석의 시범 검색
        { // 속성 학습 검사 시작
            var kind = !FirstPlayProgress.Has(FirstPlayStep.Physical) ? GemType.Physical // 첫 실제 물리 피해가 없는 경우
                : !FirstPlayProgress.Has(FirstPlayStep.Magic) ? GemType.Magic // 첫 실제 마법 피해가 없는 경우
                : canHeal && !FirstPlayProgress.Has(FirstPlayStep.Heal) ? GemType.Heal // 체력이 줄었을 때만 회복 시범
                : !FirstPlayProgress.Has(FirstPlayStep.Chaos) ? GemType.Chaos // 첫 행동 지연이 없는 경우
                : !FirstPlayProgress.Has(FirstPlayStep.Balance) ? GemType.Balance : (GemType?)null; // 남은 균형 보석 또는 완료한 속성 학습
            if (!kind.HasValue || !FindRoute(2, kind)) return false; // 다음 보드에서 실습할 보석은 이번 안내에서 건너뜀
            ShowRoute(FirstPlayLesson.Gems, 2, kind); // 실제로 이어지는 보석을 선택하는 시범
            return true; // 같은 프레임의 다른 안내 표시 방지
        } // 속성 학습 검사 끝

        private void ShowRoute(FirstPlayLesson page, int length, GemType? kind = null, RectTransform context = null) // 현재 보드에서 실습할 경로 위에 손 시범 그리기
        { // 경로 시범 시작
            points.Clear(); // 지난 프레임의 화면 좌표 제거
            var path = puzzle.Connection.Count == 0 ? GetRoute(length, kind) ?? GetRoute(length, null) : null; // 직접 드래그 중이면 경로 시범 중단
            if (path != null) // 실제로 연결 가능한 시범 경로 확인
            { // 보석의 실제 화면 좌표 연결 시작
                foreach (var position in path) points.Add(guideBoard.WorldCellCenter(position)); // 보석 위치에 따라 전체 시범 경로 배치
                if (page == FirstPlayLesson.Correct) // 빈 곳 놓기와 이미 선택한 보석 돌아가기 시범
                { // 취소 안내의 끝점 설정 시작
                    if (!FirstPlayProgress.Has(FirstPlayStep.Backtrack)) points.Add(points[0]); // 직전 보석으로 돌아가는 손 이동
                    else // 화면 안에서 보드 밖에 놓는 시범
                    { // 취소 시범의 끝 좌표 시작
                        var area = (RectTransform)guideBoard.transform; // 실제 드래그를 받는 보드 사각형
                        var row = area.InverseTransformPoint(points[points.Count - 1]).y; // 마지막 보석과 같은 높이
                        points.Add(area.TransformPoint(new Vector3(area.rect.xMin - 34f, row))); // 화면을 벗어나지 않는 보드 왼쪽의 취소 위치
                    } // 취소 시범의 끝 좌표 끝
                } // 취소 안내의 끝점 설정 끝
            } // 보석의 실제 화면 좌표 연결 끝
            coach.Show(page, route: points, context: puzzle.Connection.Count == 0 ? context : null); // 위쪽 말풍선과 실제 보석 경로 표시
        } // 경로 시범 끝

        private bool FindRoute(int length, GemType? kind) => GetRoute(length, kind) != null; // 현재 행동력으로 시범 경로를 실행할 수 있는지 확인

        private BoardPosition[] GetRoute(int length, GemType? kind) // 현재 보드에서 이용 가능한 경로 선택
        { // 시범용 경로 확인 시작
            var board = puzzle.Board; // 현재 플레이어가 직접 조작하는 보드
            if (board == null || guideBoard.Layout == null || puzzle.ActionPointLimit < length) return null; // 입력할 수 없는 경로는 표기하지 않음
            var key = (length, kind); // 개수와 보석 종류가 같은 탐색 조건 확인
            if (routeCache.TryGetValue(key, out var saved)) return saved; // 성공과 실패를 보드 변경 전까지 재사용
            route.Clear(); // 현재 단계에서 새 경로 검색
            for (var index = 0; index < board.CellCount; index++) // 왼쪽 아래에 배치한 연습 경로부터 조회
            { // 시작 보석 확인 시작
                var start = board.FromIndex(index); // 현재 검사할 시작 칸
                var gem = board[start]; // 시작 칸의 실제 보석 종류
                if (board.IsLocked(start) || (kind.HasValue ? gem != kind.Value : gem == GemType.Rainbow)) continue; // 잠금 상태와 시범에 필요한 보석 종류 확인
                var required = kind ?? (length > 2 ? gem : (GemType?)null); // 콤보는 같은 속성, 일반 시범은 혼합 연결 허용
                if (!FindAdjacentRoute(board, start, required, length)) continue; // 현재 위치에서 끝까지 연결할 수 있는지 확인
                return routeCache[key] = route.ToArray(); // 시범에 이용할 실제 경로 원본 보관
            } // 시작 보석 확인 끝
            return routeCache[key] = null; // 보드가 바뀔 때까지 같은 조건의 실패 보관
        } // 시범용 경로 확인 끝

        private bool FindAdjacentRoute(Board board, BoardPosition position, GemType? gem, int length) // 규칙에 맞게 연결된 최대 일곱 칸을 확인
        { // 인접 시범 경로 확장 시작
            route.Add(position); // 현재 경로에 시작점 또는 다음 보석 추가
            if (route.Count == length) return true; // 실제 조작에 필요한 길이 확보
            for (var row = Math.Max(0, position.Row - 1); row <= Math.Min(board.Rows - 1, position.Row + 1); row++) // 위아래 인접 행의 안전한 범위
            { // 인접 행 시작
                for (var column = Math.Max(0, position.Column - 1); column <= Math.Min(board.Columns - 1, position.Column + 1); column++) // 대각선을 포함한 인접 열
                { // 이웃 보석 확인 시작
                    var neighbor = new BoardPosition(row, column); // 다음 시범 후보 칸
                    if (route.Contains(neighbor) || board.IsLocked(neighbor)) continue; // 이미 선택한 칸과 막힌 칸 제외
                    if (gem.HasValue ? board[neighbor] != gem.Value : board[neighbor] == GemType.Rainbow) continue; // 보석 종류와 무지개 구분을 따르는 연결
                    if (FindAdjacentRoute(board, neighbor, gem, length)) return true; // 조건에 맞는 끝점을 찾은 경로 유지
                } // 이웃 보석 확인 끝
            } // 인접 행 끝
            route.RemoveAt(route.Count - 1); // 이 갈래에서 완성할 수 없으면 이전 위치로 복귀
            return false; // 다른 인접 칸 또는 시작 위치에서 다시 확인
        } // 인접 시범 경로 확장 끝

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

        private void OnExplicitCancel() // 플레이어가 의도적으로 경로를 취소한 경우
        { // 취소 학습 확인 시작
            if (firstPlay) FirstPlayProgress.Record(FirstPlayStep.Cancel); // 잘못 놓은 한 칸이나 모달 전환과 구분해 저장
        } // 취소 학습 확인 끝

        private void OnConnectionConfirmed(IReadOnlyList<BoardPosition> path) // 유효한 경로의 제거 시작
        { // 확정 처리 시작
            previousLength = 0; // 다음 조작의 비교값 초기화
            resolving = true; // 턴 넘기기와 다른 보드 변경을 기록
            bonusBefore = puzzle.NextTurnBonus; // 균형 보석으로 행동력이 실제 증가하는지 비교
            pendingPath = FirstPlayStep.None; // 현재 보충에만 적용할 성공 항목 초기화
            if (path.Count > 1) Record(TutorialAction.Connect); // 단독 클릭과 구분한 연결 기록
            var isRainbow = puzzle.Board[path[0]] == GemType.Rainbow; // 무지개 스킬 경로 확인
            if (firstPlay && !isRainbow && path.Count > 1) pendingPath |= FirstPlayStep.Connect; // 실제 보충 이후 첫 일반 경로 완료 처리
            ShowFeedback(isRainbow ? path.Count == 1 ? "무지개 클릭 스킬" : "무지개 필살기" : $"보석 {path.Count}개 확정 · 제거 중"); // 확정한 행동의 피드백
        } // 확정 처리 끝

        private void OnEffectsResolved(EffectSummary summary) // 강화 보석의 발동과 생성 정보
        { // 특수 효과 감지 시작
            createdGem = summary.CreatedSpecial; // 낙하와 보충 이후 표시할 보석 종류
            if (firstPlay && summary.ComboCount > 0) pendingPath |= FirstPlayStep.Combo; // 같은 속성 연속 콤보의 실제 발동 기록
            if (firstPlay && puzzle.NextTurnBonus > bonusBefore) pendingPath |= FirstPlayStep.Balance; // 다음 턴 행동력이 실제 증가한 균형 효과
            foreach (var effect in summary.Events) // 경로에서 발동한 효과 원인 확인
            { // 강화 보석 효과 조회 시작
                if (effect.Source != EffectSource.Special) continue; // 일반 및 연속 강화 효과 제외
                ShowFeedback("강화 보석 발동"); // 실제 사용한 강화 보석의 표시
                return; // 같은 경로 안내 한 번 표시
            } // 강화 보석 효과 조회 끝
        } // 특수 효과 감지 끝

        private void OnBoardChanged(Board board) // 실제 낙하와 보충을 끝낸 보드 수신
        { // 보충 완료 피드백 시작
            routeCache.Clear(); // 새 보드나 잠금·스킬 변경 이후 시범 경로 재검색
            if (!resolving) return; // 경로 처리 없는 턴 넘기기 제외
            resolving = false; // 확정 경로의 처리 종료
            if (createdGem.HasValue && createdGem != GemType.Rainbow) Record(TutorialAction.Special); // 실제 강화 보석 생성만 튜토리얼 완료 기록
            if (firstPlay) // 보드 보충이 실제 완료된 뒤 첫 플레이 기록
            { // 특수 보석과 연결 결과의 저장 시작
                if (createdGem.HasValue) pendingPath |= createdGem == GemType.Rainbow ? FirstPlayStep.RainbowCreated : FirstPlayStep.Enhanced; // 새로 남은 무지개 또는 강화 보석 기록
                FirstPlayProgress.Record(pendingPath); // 보충을 함께 마친 조작을 한 번에 저장
            } // 특수 보석과 연결 결과의 저장 끝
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
                if (firstPlay && !FirstPlayProgress.Has(FirstPlayStep.Fever)) firstFeverUntil = Time.unscaledTime + 3f; // 첫 발동에서 기존 효과와 함께 안내하는 시간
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

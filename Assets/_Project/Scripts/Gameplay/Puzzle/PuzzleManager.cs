using System;
using System.Collections.Generic;
using System.Linq;
using ProjectP.Core;
using ProjectP.Data;
using UnityEngine;

namespace ProjectP.Gameplay.Puzzle
{
    /// <summary>
    /// 퍼즐 보드 모듈. 규칙(Board·ConnectionPath·PuzzleTurn·BoardGravity)과 화면(BoardView)을 묶는다.
    /// Dev_PuzzleTest와 03_Gameplay가 같은 컴포넌트를 쓴다. 기획서 12.15 — 테스트용으로 코드를 복사하지 않는다.
    ///
    /// 한 턴의 흐름:
    ///   턴 시작(행동력 계산) → 드래그로 경로 작성(행동력만큼) → 놓기
    ///   ├ 보드 밖에서 놓기 / 우클릭·ESC / 2개 미만 → 취소, 턴 유지
    ///   ├ 턴 넘기기 → 효과와 보드 갱신 없이 턴 소모
    ///   └ 2개 이상으로 놓기 → 효과 계산(연속 배율·연속 강화) → 보석 제거·낙하·보충(5연속이면 마지막 칸에 특수 보석) → 턴 소모
    ///   → (자동 다음 턴이면) 다음 턴 시작
    /// 실제 게임에서 다음 턴은 13일차 TurnManager가 적 행동 뒤에 시작한다.
    /// </summary>
    public class PuzzleManager : MonoBehaviour
    {
        [SerializeField] private BoardView boardView;

        [Tooltip("턴을 쓰면 바로 다음 턴을 시작한다. 퍼즐 테스트용. 실제 게임에서는 TurnManager가 턴을 넘긴다.")]
        [SerializeField] private bool autoNextTurn = true;
        [SerializeField] private bool externalTurnFlow; // 전투 측에서 보드 턴을 열지 정하는 설정

        private GameDatabase database;
        private BoardGenerator generator;
        private ConnectionPath path;
        private PuzzleTurn turn;
        private System.Random refillRandom;
        private System.Random boardSkillRandom; // 보충 난수와 독립된 스킬 보석 선택 난수
        private System.Random enemyBoardRandom; // 적 보드 방해의 독립 난수
        private GemEffectSettings effectSettings;

        public Board Board { get; private set; }

        /// <summary>
        /// 보석 효과 계산에 쓰는 메인 캐릭터 스탯(기획서 6.1). 전투(11일차~)나 퍼즐 테스트가 넣는다.
        /// </summary>
        public CombatStats Stats { get; set; }
        public int Seed { get; private set; }

        /// <summary>동일 종류 연속·연속 강화·특수 보석 수치(PuzzleConfig). 시작 전에는 null.</summary>
        public ChainSettings Chain => effectSettings?.Chain;

        /// <summary>현재 그리고 있는 연결 경로 (읽기 전용).</summary>
        public IReadOnlyList<BoardPosition> Connection => path?.Positions ?? (IReadOnlyList<BoardPosition>)Array.Empty<BoardPosition>();

        /// <summary>보석 제거·낙하 연출 중. 이때는 조작할 수 없다.</summary>
        public bool IsResolving { get; private set; }

        public bool CanAct => turn != null && turn.CanAct && !IsResolving;
        public int TurnNumber => turn?.Number ?? 0;
        public int ActionPointLimit => turn?.ActionPoints.Current ?? 0;
        public int BaseActionPoints => turn?.ActionPoints.Base ?? 0;
        public int NextTurnBonus => turn?.ActionPoints.NextTurnBonus ?? 0;
        public int FeverGauge => turn?.FeverGauge ?? 0; // HUD용 피버 게이지
        public int FeverTurnsRemaining => turn?.FeverTurnsRemaining ?? 0; // HUD용 피버 남은 턴
        public int MaxGemDelay => effectSettings?.MaxDelay ?? 0; // 적별 보석 지연 상한

        /// <summary>이번 턴 행동력 중 보너스로 늘어난 몫.</summary>
        public int ActionPointBonus => turn?.ActionPoints.AppliedBonus ?? 0;

        public bool AutoNextTurn
        {
            get => autoNextTurn;
            set
            {
                autoNextTurn = value;
                if (value && !externalTurnFlow && turn != null && turn.HasActed && !IsResolving) StartTurn(); // 독립 퍼즐 화면의 자동 턴만 허용
                else TurnStateChanged?.Invoke();
            }
        }

        /// <summary>보드 내용이 바뀌었을 때(새 보드, 제거·보충 완료) 호출된다.</summary>
        public event Action<Board> BoardChanged;

        /// <summary>턴 번호·행동력·조작 가능 여부가 바뀌었을 때 호출된다.</summary>
        public event Action TurnStateChanged;

        /// <summary>경로가 시작되거나 늘어나거나 되돌려질 때 호출된다.</summary>
        public event Action<IReadOnlyList<BoardPosition>> ConnectionChanged;

        /// <summary>2개 이상으로 놓아 보석을 사용했을 때. 이 직후 제거·낙하 연출이 시작된다.</summary>
        public event Action<IReadOnlyList<BoardPosition>> ConnectionConfirmed;

        /// <summary>
        /// 사용한 경로의 보석 효과 결과표. 순서대로 처리된 효과와 합계가 들어 있다(기획서 5.5).
        /// 피해·회복·지연은 받는 쪽(전투·퍼즐 테스트)이 적용한다. 균형 보너스는 PuzzleManager가 다음 턴 행동력에 바로 반영한다.
        /// </summary>
        public event Action<EffectSummary> EffectsResolved;
        public event Action<bool> RainbowSkillActivated; // 무지개 클릭과 필살기 연결의 전투 발동 알림

        /// <summary>새 턴이 시작될 때 턴 번호와 함께 호출된다.</summary>
        public event Action<int> TurnStarted;

        public event Action TurnPassed; // 턴 넘기기 알림
        public event Action PlayerActionCompleted; // 경로 보충 완료 또는 턴 넘기기 완료 신호

        /// <summary>보드 밖에서 놓거나 최소 연결 수에 못 미치거나 우클릭·ESC로 취소한 경우의 턴 유지 알림.</summary>
        public event Action ConnectionCanceled;
        public event Action ConnectionCanceledByPlayer; // 보드 밖 놓기와 명시적인 취소 키의 별도 학습 이벤트

        private void Start()
        {
            if (!GameServices.IsReady)
            {
                Debug.LogError("[PuzzleManager] 전역 서비스가 없습니다. 00_Boot를 거쳤는지 확인하세요.");
                return;
            }

            database = GameServices.Data.Database;
            generator = new BoardGenerator(database.Gems.Where(gem => gem != null).Select(gem => (gem.Type, gem.SpawnWeight)));

            var config = database.Puzzle;
            var chain = new ChainSettings(
                config.ChainBonusPerGem, config.ComboLength, config.ComboDamageRatio, config.ComboHealRatio,
                config.ComboDelay, config.ComboActionPoints, config.SpecialLength,
                new Dictionary<GemType, float>
                {
                    { GemType.Physical, config.SpecialPhysicalPower },
                    { GemType.Magic, config.SpecialMagicPower },
                    { GemType.Heal, config.SpecialHealPower },
                    { GemType.Chaos, config.SpecialChaosDelay },
                    { GemType.Balance, config.SpecialBalanceActionPoints }
                });
            effectSettings = new GemEffectSettings(
                database.Gems.Where(gem => gem != null).ToDictionary(gem => gem.Type, gem => gem.EffectCoefficient),
                config.ChaosDelayPerGem, config.MaxChaosDelay, config.BalanceActionPointsPerGem, config.MaxNextTurnActionPoints, chain);
            Regenerate();
        }

        /// <summary>새 보드로 처음부터 시작한다(턴 1). 시드를 주지 않으면 무작위 시드를 쓴다. 기본 행동력 설정은 유지한다.</summary>
        internal void PlaceOpeningSpecial(GemType gem) // 전투 시작 보드에 구매한 특수 보석 배치
        { // 특수 보석 배치 시작
            var position = default(BoardPosition); // 배치할 일반 보석 위치
            var found = false; // 보드에 사용 가능한 칸 확인
            for (var index = 0; index < Board.CellCount; index++) // 아래 왼쪽부터 결정적인 위치 탐색
            { // 일반 보석 탐색 시작
                var cell = Board.FromIndex(index); // 후보 칸 조회
                if (Board.IsSpecial(cell)) continue; // 이미 배치한 특수 보석 보존
                if (!found) position = cell; // 같은 종류가 없을 때 사용할 첫 일반 칸
                found = true; // 최소 한 일반 칸 발견
                if (Board[cell] != gem) continue; // 같은 종류의 보석 위치 우선
                position = cell; // 특수화할 같은 종류의 보석
                break; // 확정 위치의 추가 검사 종료
            } // 일반 보석 탐색 끝
            if (!found) return; // 모든 칸이 특수 보석인 경우 제외
            Board[position] = gem; // 구매한 특수 보석의 속성 설정
            Board.SetSpecial(position, true); // 보드와 HUD에 표시할 특수 상태
            boardView.Render(Board, database.GetGem); // 실제 보드의 특수 보석 다시 표시
            boardView.SetLocked(true); // 첫 턴 시작 전까지 조작 잠금
        } // 특수 보석 배치 끝

        public void Regenerate(int? seed = null, bool practice = false) // 시드로 보드를 생성하고 첫 연습 경로 보장
        {
            if (generator == null) return;

            CancelConnection();
            IsResolving = false;

            var config = database.Puzzle;
            Seed = seed ?? UnityEngine.Random.Range(0, 1_000_000);
            Board = generator.Generate(config.Rows, config.Columns, Seed);
            if (practice) // 새 플레이어의 첫 연습이 진행 중인 경우
            { // 최소 연결과 강화 경로 배치 시작
                for (var column = 0; column < Math.Min(Board.Columns, config.SpecialLength); column++) Board[new BoardPosition(0, column)] = GemType.Physical; // 아래 줄에 이어 볼 수 있는 물리 보석 배치
            } // 최소 연결과 강화 경로 배치 끝
            refillRandom = new System.Random(unchecked(Seed * 31 + 7)); // 같은 시드 = 같은 보충 순서
            boardSkillRandom = new System.Random(unchecked(Seed * 37 + 13)); // 같은 보드 시드의 스킬 변환 재현
            enemyBoardRandom = new System.Random(unchecked(Seed * 41 + 19)); // 적 효과가 일반 보석 보충 난수에 영향을 주지 않도록 분리
            turn = new PuzzleTurn(new ActionPoints(turn?.ActionPoints.Base ?? config.BaseActionPoints, config.MaxNextTurnActionPoints));
            path = new ConnectionPath(Board, config.MinConnection);

            boardView.Render(Board, database.GetGem);
            if (externalTurnFlow) boardView.SetLocked(true); // 전투가 입력을 열기 전에는 보드 잠금
            BoardChanged?.Invoke(Board);
            if (!externalTurnFlow) StartTurn(); // 독립 퍼즐 테스트에서만 첫 턴 자동 시작
        }

        /// <summary>다음 턴을 시작한다. 행동력을 새로 계산하고 보드 조작을 연다.</summary>
        public void StartTurn()
        {
            if (turn == null || IsResolving || turn.CanAct) return; // 진행 중인 턴의 중복 시작 방지

            CancelConnection();
            var previouslyInFever = turn.FeverTurnsRemaining > 0; // 연속 턴이 아닌 첫 피버의 판정
            turn.StartTurn();
            if (!previouslyInFever && turn.FeverTurnsRemaining > 0) GameServices.Audio?.PlayCue(GameSound.Fever); // 실제 피버 시작에서만 발동음
            path.MaxLength = turn.ActionPoints.Current;
            boardView.SetLocked(false);
            TurnStarted?.Invoke(turn.Number);
            TurnStateChanged?.Invoke();
        }

        /// <summary>기본 행동력을 바꾼다. 다음 턴부터 적용된다. (개발용 조정, 기획서 11.3 — 행동력 6의 적정성 검증)</summary>
        public void SetBaseActionPoints(int value)
        {
            if (turn == null) return;

            turn.ActionPoints.SetBase(Mathf.Max(1, value));
            TurnStateChanged?.Invoke();
        }

        public GemData GetGem(BoardPosition position) => database.GetGem(Board[position]);

        public bool ReserveActionPoints(int amount) // 첫 턴 패시브와 스킬의 다음 턴 행동력
        { // 행동력 예약 시작
            if (turn == null || amount < 1) return false; // 보드 준비 전과 0 이하 효과 제외
            var before = turn.ActionPoints.NextTurnBonus; // 예약 전 보너스 확인
            turn.ActionPoints.AddNextTurnBonus(amount); // 기존 행동력 상한과 합산
            if (before == turn.ActionPoints.NextTurnBonus) return false; // 상한으로 지급되지 않은 스킬 거부
            TurnStateChanged?.Invoke(); // HUD에 예약 행동력 갱신
            return true; // 행동력 지급 적용
        } // 행동력 예약 끝

        public bool TryChangeGems(SkillEffectKind kind, int count, GemType source, GemType result) // 입력 경로를 시작하기 전 스킬 보석 변환
        { // 스킬 보석 갱신 시작
            if (!CanAct || path.IsActive) return false; // 보드가 잠겼거나 경로를 그리는 상태 제외
            if (BoardSkillChanges.Apply(Board, kind, count, source, result, boardSkillRandom) == 0) return false; // 바뀔 일반 보석이 없으면 실패
            boardView.Render(Board, database.GetGem); // 기존 보드에 변경된 보석만 반영
            BoardChanged?.Invoke(Board); // 스킬로 바뀐 보드 상태 알림
            return true; // 변환 성공
        } // 스킬 보석 갱신 끝

        public void LockTurnInput() // 스킬 승리 시 턴 소비 이벤트 없이 현재 입력 잠금
        { // 전투 입력 종료 시작
            if (!CanAct) return; // 입력이 가능할 때만 종료
            CancelConnection(); // 아직 확정되지 않은 경로 정리
            turn.MarkActed(); // 현재 보드의 재입력 방지
            boardView.SetLocked(true); // 보드 잠금 화면 적용
            TurnStateChanged?.Invoke(); // 행동력 화면 갱신
        } // 전투 입력 종료 끝

        public void ApplyEnemyBoardEffect(EnemySkillData action) // 적 스킬별 보드 방해 효과 적용
        { // 적 보드 방해 시작
            if (Board == null || IsResolving || CanAct) return; // 적 단계의 정리된 보드에서만 적용
            if (action.BoardEffect != EnemyBoardEffect.Lock || action.BoardTarget != EnemyBoardTarget.RandomNormalGem) return; // 에셋에 지정된 지원 대상과 효과 확인
            if (BoardSkillChanges.LockRandomNormalGems(Board, action.BoardCellCount, action.DurationTurns, enemyBoardRandom) == 0) return; // 유효한 일반 보석이 없으면 생략
            boardView.RefreshGemLocks(Board); // 이번 적 단계에 적용된 잠금 표시
            BoardChanged?.Invoke(Board); // 보드가 변경되었음을 알림
        } // 적 보드 방해 끝

        public bool BeginConnection(BoardPosition position)
        {
            if (!CanAct || path.Begin(position) != ConnectionResult.Added) return false;

            ConnectionChanged?.Invoke(path.Positions);
            GameServices.Audio?.PlayCue(GameSound.GemSelect); // 첫 보석 선택이 성공했을 때의 짧은 효과음
            return true;
        }

        public ConnectionResult ExtendConnection(BoardPosition position)
        {
            if (!CanAct) return ConnectionResult.NotStarted;

            var result = path.TryAdd(position);
            if (result == ConnectionResult.Added) GameServices.Audio?.PlayCue(GameSound.GemSelect); // 경로가 늘어날 때만 보석 선택음
            if (result == ConnectionResult.Added || result == ConnectionResult.Backtracked) ConnectionChanged?.Invoke(path.Positions);
            return result;
        }

        /// <summary>보드 안에서 최소 개수 이상으로 놓은 경로만 확정한다.</summary>
        public void EndConnection(bool outsideBoard, bool allowSingleRainbow = false) // 점유 경계와 보석 종류에 따른 확정
        {
            if (!CanAct || path == null || !path.IsActive) return; // 유효한 입력 경로 확인
            var isRainbow = path.IsRainbow; // 일반 보석 효과와 무지개 스킬 구분

            if (outsideBoard || !path.TryConfirm(out var confirmed, allowSingleRainbow)) // 경계 안 확정과 무지개 클릭 검증
            { // 미완성 경로 취소 시작
                CancelConnection(playerRequested: outsideBoard); // 보드 밖 놓기만 실제 취소 조작으로 구분
                return; // 취소된 입력의 이후 처리 생략
            } // 미완성 경로 취소 끝

            turn.MarkActed(); // 일반 연결과 같은 플레이어 턴 소비
            IsResolving = true; // 새로운 턴이나 입력 방지
            GameServices.Audio?.PlayCue(GameSound.GemConfirm); // 확정 효과음
            ConnectionConfirmed?.Invoke(confirmed); // 전투에 실제 행동 시작 알림
            if (isRainbow) // 단독 클릭 또는 필살기 경로 확인
            { // 무지개 스킬 처리 시작
                RainbowSkillActivated?.Invoke(confirmed.Count == ConnectionPath.RainbowUltimateLength); // 선택한 클릭 스킬 또는 필살기 발동
                Resolve(confirmed, null); // 사용한 무지개 보석만 제거하고 보충
                return; // 일반 보석 피해와 피버 충전 중복 방지
            } // 무지개 스킬 처리 끝

            var summary = ApplyEffects(confirmed); // 일반 보석 경로의 순서대로 효과 적용
            turn.ChargeFever(confirmed.Count, summary.ComboCount); // 확정 경로의 피버 게이지 충전
            Resolve(confirmed, summary.CreatedSpecial); // 일반 제거와 새 강화·무지개 보석 낙하 처리
        }

        public void PassTurn() // 보드 갱신 없는 턴 넘기기
        { // 턴 넘기기 시작
            if (!CanAct) return; // 이미 소비한 턴의 중복 처리 방지
            CancelConnection(); // 확정 전 경로 취소
            turn.MarkActed(); // 이번 턴의 행동 소비
            TurnPassed?.Invoke(); // UI와 턴 기록에 결과 전달
            FinishAction(); // 다음 턴 대기 또는 시작
        } // 턴 넘기기 끝

        /// <summary>우클릭·ESC 취소. 기획서 5.3 — 턴은 유지된다.</summary>
        public void CancelConnection(bool playerRequested = false) // 입력 또는 전투 상태가 바뀔 때 경로 취소
        { // 경로 취소 시작
            if (path == null || !path.IsActive) return; // 취소할 경로가 없으면 이벤트 생략

            path.Cancel(); // 선택한 경로 초기화
            if (playerRequested) ConnectionCanceledByPlayer?.Invoke(); // 보드 밖, Esc 또는 우클릭으로 취소했음을 기록
            ConnectionCanceled?.Invoke(); // 기존 경로 피드백과 UI 초기화
        } // 경로 취소 끝

        /// <summary>
        /// 사용한 보석의 효과를 연결 순서대로 계산해 알린다(기획서 5.5). 보석이 사라지기 전에 종류를 읽어야 한다.
        /// 균형 보석의 다음 턴 행동력은 여기서 바로 반영한다.
        /// </summary>
        private EffectSummary ApplyEffects(IReadOnlyList<BoardPosition> used)
        {
            var summary = Evaluate(used);

            if (summary.NextTurnActionPoints > 0) turn.ActionPoints.AddNextTurnBonus(summary.NextTurnActionPoints);
            EffectsResolved?.Invoke(summary);
            return summary;
        }

        /// <summary>
        /// 지금 그리는 경로를 놓으면 나올 효과(연속 배율·연속 강화·특수 보석 생성 포함). 경로가 없으면 null.
        /// 드래그 중 실시간 표시(ConnectionView·ConnectionPreviewView)가 쓴다. 적의 HP·처치 여부는 모르므로 대상 적용 전 값이다.
        /// </summary>
        public EffectSummary PreviewEffects() =>
            path != null && path.IsActive && path.Count > 0 && effectSettings != null ? Evaluate(path.Positions) : null;

        private EffectSummary Evaluate(IReadOnlyList<BoardPosition> positions) => // 미리보기와 확정 공통 계산
            GemEffectResolver.Resolve(positions.Select(Board.GetPathGem).ToList(), Stats, effectSettings, _ => turn.FeverMultiplier); // 현재 턴의 피버 배율 전달

        /// <summary>
        /// 사용한 보석을 없애고 남은 보석을 내린 뒤 위에서 새 보석을 채운다. 기획서 5.1
        /// 5연속 이상은 강화, 7연속 이상은 무지개 하나를 마지막 칸에 생성하고 같은 순서로 낙하.
        /// </summary>
        private void Resolve(IReadOnlyList<BoardPosition> used, GemType? createdSpecial)
        {
            TurnStateChanged?.Invoke();

            var removed = used;
            BoardPosition? created = null;
            if (createdSpecial.HasValue)
            {
                var last = used[used.Count - 1];
                removed = used.Take(used.Count - 1).ToList();
                Board[last] = createdSpecial.Value;
                Board.SetSpecial(last, createdSpecial.Value != GemType.Rainbow); // 무지개는 고유 이미지로 표시하는 새 속성
                created = last;
            }

            var drops = BoardGravity.Collapse(Board, removed, () => generator.Pick(refillRandom));
            if (created.HasValue) created = LandingOf(created.Value, drops);

            boardView.PlayResolve(removed, drops, Board, database.GetGem, created, () =>
            {
                IsResolving = false;
                FinishAction(boardChanged: true); // 낙하 완료 후 보드 상태와 잠금 만료를 함께 처리
            });
        }

        /// <summary>낙하 뒤 그 보석이 도착한 칸. 움직이지 않았으면 제자리.</summary>
        private static BoardPosition LandingOf(BoardPosition from, IEnumerable<GemDrop> drops)
        {
            foreach (var drop in drops)
            {
                if (!drop.Spawned && drop.To.Column == from.Column && drop.FromRow == from.Row) return drop.To;
            }

            return from;
        }

        private void FinishAction(bool boardChanged = false) // 보드 정리 또는 턴 넘기기가 끝난 플레이어 행동 완료
        {
            var unlocked = Board.AdvanceLocks(); // 다음 적 행동 전에 사용한 플레이어 턴의 잠금 차감
            if (unlocked) boardView.RefreshGemLocks(Board); // 만료된 보석의 잠금 표시 해제
            if (boardChanged || unlocked) BoardChanged?.Invoke(Board); // 변화가 있는 최종 보드 알림
            if (autoNextTurn && !externalTurnFlow) // 독립 퍼즐의 자동 턴 처리
            {
                PlayerActionCompleted?.Invoke(); // 보드 처리가 끝난 현재 턴의 완료 알림
                StartTurn();
                return;
            }

            boardView.SetLocked(true);
            TurnStateChanged?.Invoke();
            PlayerActionCompleted?.Invoke(); // 보드를 잠근 뒤 전투 관리자에 완료 알림
        }
    }
}

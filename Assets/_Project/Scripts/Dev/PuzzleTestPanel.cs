using System.Collections.Generic;
using System.Text;
using ProjectP.Data;
using ProjectP.Gameplay.Puzzle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectP.Dev
{
    /// <summary>
    /// Dev_PuzzleTest 전용 제어 화면. 기획서 12.15
    /// 실제 PuzzleManager를 그대로 쓰고, 보드 재생성·시드·보석 분포·연결 기록·턴·행동력 조정만 추가한다.
    /// </summary>
    public class PuzzleTestPanel : MonoBehaviour
    {
        private const int MaxLogEntries = 5;
        private const string IdleStatus = "드래그로 보석을 이어 보세요";

        [SerializeField] private PuzzleManager puzzle;
        [SerializeField] private TMP_Text seedText;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private TMP_InputField seedInput;
        [SerializeField] private Button regenerateButton;
        [SerializeField] private Button seedButton;
        [SerializeField] private GemType[] statTypes;
        [SerializeField] private TMP_Text[] statTexts;
        [SerializeField] private TMP_Text connectionStatusText;
        [SerializeField] private TMP_Text connectionLogText;

        [Header("턴·행동력")]
        [SerializeField] private TMP_Text turnText;
        [SerializeField] private Button nextTurnButton;
        [SerializeField] private Toggle autoTurnToggle;
        [SerializeField] private Button actionPointMinusButton;
        [SerializeField] private Button actionPointPlusButton;
        [SerializeField] private TMP_Text actionPointBaseText;

        private readonly LinkedList<string> log = new LinkedList<string>();
        private string pendingPath;
        private TMP_Text nextTurnLabel; // 턴 넘기기와 다음 턴 버튼 문구

        private void OnEnable()
        {
            puzzle.BoardChanged += Refresh;
            puzzle.TurnStateChanged += RefreshTurn;
            puzzle.ConnectionChanged += OnConnectionChanged;
            puzzle.ConnectionConfirmed += OnConnectionConfirmed;
            puzzle.EffectsResolved += OnEffectsResolved;
            puzzle.TurnPassed += OnTurnPassed; // 턴 넘기기 로그 연결
            puzzle.ConnectionCanceled += OnConnectionCanceled;
        }

        private void OnDisable()
        {
            puzzle.EffectsResolved -= OnEffectsResolved;
            puzzle.BoardChanged -= Refresh;
            puzzle.TurnStateChanged -= RefreshTurn;
            puzzle.ConnectionChanged -= OnConnectionChanged;
            puzzle.ConnectionConfirmed -= OnConnectionConfirmed;
            puzzle.TurnPassed -= OnTurnPassed; // 턴 넘기기 로그 연결 해제
            puzzle.ConnectionCanceled -= OnConnectionCanceled;
        }

        private void Start()
        {
            regenerateButton.onClick.AddListener(() => puzzle.Regenerate());
            seedButton.onClick.AddListener(RegenerateWithInputSeed);
            seedInput.onSubmit.AddListener(_ => RegenerateWithInputSeed());

            nextTurnLabel = nextTurnButton.GetComponentInChildren<TMP_Text>(); // 기존 버튼 글자 참조
            nextTurnButton.onClick.AddListener(OnTurnButtonClicked); // 턴 상태에 맞는 버튼 동작
            autoTurnToggle.onValueChanged.AddListener(isOn => puzzle.AutoNextTurn = isOn);
            actionPointMinusButton.onClick.AddListener(() => puzzle.SetBaseActionPoints(puzzle.BaseActionPoints - 1));
            actionPointPlusButton.onClick.AddListener(() => puzzle.SetBaseActionPoints(puzzle.BaseActionPoints + 1));

            connectionStatusText.text = IdleStatus;
            connectionLogText.text = "";
            if (puzzle.Board != null) Refresh(puzzle.Board);
            RefreshTurn();
        }

        private void RegenerateWithInputSeed()
        {
            if (int.TryParse(seedInput.text, out var seed)) puzzle.Regenerate(seed);
            else Debug.LogWarning($"[PuzzleTestPanel] 시드는 정수여야 합니다: '{seedInput.text}'");
        }

        private void Refresh(Board board)
        {
            seedText.text = puzzle.Seed.ToString();
            summaryText.text = $"{board.Rows} × {board.Columns} · {board.CellCount}칸 · 특수 {board.SpecialCount}";

            for (var i = 0; i < statTypes.Length && i < statTexts.Length; i++)
            {
                var count = board.Count(statTypes[i]);
                statTexts[i].text = $"{count}개 · {count * 100f / board.CellCount:0}%";
            }
        }

        private void RefreshTurn()
        {
            var state = puzzle.IsResolving ? "보석 정리 중"
                : puzzle.CanAct ? "연결 가능"
                : "다음 턴 대기";
            turnText.text = $"턴 {puzzle.TurnNumber}  ·  {state}";

            actionPointBaseText.text = puzzle.BaseActionPoints.ToString();
            actionPointMinusButton.interactable = puzzle.BaseActionPoints > 1;
            actionPointPlusButton.interactable = puzzle.BaseActionPoints < ActionPoints.Maximum; // 개발 씬에서도 행동력 20에서 증가 버튼 잠금
            nextTurnButton.interactable = puzzle.TurnNumber > 0 && !puzzle.IsResolving; // 보드 정리 중에는 버튼 잠금
            if (nextTurnLabel != null) nextTurnLabel.text = puzzle.CanAct ? "턴 넘기기" : "다음 턴"; // 행동 가능 여부에 맞는 안내
            autoTurnToggle.SetIsOnWithoutNotify(puzzle.AutoNextTurn);
        }

        private void OnConnectionChanged(IReadOnlyList<BoardPosition> positions) =>
            connectionStatusText.text = $"연결 중 · {positions.Count}개";

        private void OnConnectionCanceled() => connectionStatusText.text = "취소됨 · 턴 유지";

        // 사용 직후 효과 결과표가 이어서 오므로, 경로 표시를 잠시 들고 있다가 효과와 함께 기록한다.
        private void OnConnectionConfirmed(IReadOnlyList<BoardPosition> positions)
        {
            connectionStatusText.text = IdleStatus;
            pendingPath = Describe(positions);
        }

        private void OnEffectsResolved(EffectSummary summary)
        {
            var parts = new List<string>();
            if (summary.TotalDamage > 0) parts.Add($"<color=#FF6E6E>피해 {summary.TotalDamage:0.##}</color>"); // 소수점 피해 로그
            if (summary.Heal > 0) parts.Add($"<color=#50DC96>회복 {summary.Heal:0.##}</color>"); // 소수점 회복 로그
            if (summary.Delay > 0) parts.Add($"<color=#B496FF>지연 요청+{summary.Delay}</color>"); // 대상 상한 적용 전 요청량
            if (summary.NextTurnActionPoints > 0) parts.Add($"<color=#4FC3F7>행동력+{summary.NextTurnActionPoints}</color>");
            if (summary.ComboCount > 0) parts.Add($"<color=#F2C14E>연속 강화 {summary.ComboCount}</color>");
            if (summary.CreatedSpecial.HasValue) parts.Add("<color=#F2C14E>특수 생성</color>");

            AddLog($"{pendingPath} → {(parts.Count > 0 ? string.Join(" · ", parts) : "효과 없음")}");
            pendingPath = null;
        }

        private void OnTurnButtonClicked() // 개발 화면의 턴 버튼 입력
        { // 버튼 처리 시작
            if (puzzle.CanAct) puzzle.PassTurn(); // 플레이어의 행동을 건너뛰기
            else puzzle.StartTurn(); // 수동 대기 상태에서 다음 턴 시작
        } // 버튼 처리 끝

        private void OnTurnPassed() // 턴 넘기기 결과 기록
        {
            connectionStatusText.text = IdleStatus;
            AddLog("턴 넘기기"); // 보석 사용 없는 행동 로그
        }

        private void AddLog(string entry)
        {
            log.AddFirst($"<color=#A8AFC7>턴 {puzzle.TurnNumber}</color>  {entry}");
            while (log.Count > MaxLogEntries) log.RemoveLast();
            connectionLogText.text = string.Join("\n", log);
        }

        /// <summary>경로를 보석 이름 첫 글자로 보여준다. 글자 색은 보석 색.</summary>
        private string Describe(IReadOnlyList<BoardPosition> positions)
        {
            var builder = new StringBuilder();
            foreach (var position in positions)
            {
                var gem = puzzle.GetGem(position);
                var letter = gem != null && !string.IsNullOrEmpty(gem.DisplayName) ? gem.DisplayName.Substring(0, 1) : "?";
                var color = gem != null ? ColorUtility.ToHtmlStringRGB(gem.Color) : "FF00FF";
                // 특수 보석은 밑줄로 구분한다.
                builder.Append(puzzle.Board.IsSpecial(position) ? $"<color=#{color}><u>{letter}</u></color>" : $"<color=#{color}>{letter}</color>");
            }

            return builder.ToString();
        }
    }
}
